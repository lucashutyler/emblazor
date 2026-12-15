import { alignment } from './format.js';
import { columnName } from './references.js';

/** How far below its last row a sheet can be written in. */
export const MAX_NEW_ROWS = 100000;
/** As many columns as the server takes in one sheet. */
export const MAX_COLUMNS = 1000;
export const ROW_HEIGHT = 28;
export const COLUMN_WIDTH = 100;
const HEADER_WIDTH = 56;
// Browsers stop laying elements out correctly somewhere past this height, so a longer sheet's track is scaled.
const MAX_TRACK = 8000000;
const BLANK_ROWS = 1000;
const EXTEND_WITHIN = 200;
const BLANK_COLUMNS = 50;
const EXTEND_WITHIN_COLUMNS = 20;

/**
 * Draws the part of a sheet that's in view. The scroll container holds a track as tall as the sheet and a sticky layer
 * as large as the view, on which rows are placed by hand: that keeps headers and frozen panes simple and lets the track
 * be scaled for sheets taller than a browser allows.
 */
export class GridView {
    #frame = 0;
    #rows = new Map();
    #pool = [];
    #offset = 0;
    #ratio = 1;
    #limit = 0;
    #blank = BLANK_ROWS;
    #blankColumns = BLANK_COLUMNS;
    #abort = new AbortController();
    #observer;

    constructor(container, { classes, format, editable, loads, taken, onScroll }) {
        this.container = container;
        this.classes = classes;
        this.format = format;
        this.editable = editable;
        this.loads = loads;
        this.taken = taken;
        this.onScroll = onScroll;
        this.sheet = null;
        this.active = { row: 0, column: 0 };
        this.head = { row: 0, column: 0 };
        this.kind = 'cells';
        this.visible = { top: 0, bottom: 0 };
        this.preview = null;

        container.dataset.eSheetScroll = '';
        container.tabIndex = -1;
        this.track = element('div', { eSheetTrack: '' });
        this.layer = element('div', { eSheetLayer: '' });
        this.layer.setAttribute('role', 'grid');
        this.layer.setAttribute('aria-multiselectable', 'true');
        this.header = element('div', { eSheetRow: 'header' });
        this.header.setAttribute('role', 'row');
        this.header.setAttribute('aria-rowindex', '1');
        this.handle = element('div', { eSheetHandle: '' });
        this.handle.hidden = true;
        this.layer.append(this.header, this.handle);
        this.track.append(this.layer);
        container.append(this.track);

        const { signal } = this.#abort;
        container.addEventListener('scroll', () => this.#onScroll(), { signal, passive: true });
        container.addEventListener('wheel', event => this.#onWheel(event), { signal, passive: false });
        this.#observer = new ResizeObserver(() => this.draw());
        this.#observer.observe(container);
    }

    dispose() {
        cancelAnimationFrame(this.#frame);
        this.#abort.abort();
        this.#observer.disconnect();
    }

    show(sheet) {
        this.sheet = sheet;
        this.active = this.head = { row: 0, column: 0 };
        this.kind = 'cells';
        this.#offset = 0;
        this.#blank = BLANK_ROWS;
        this.#blankColumns = BLANK_COLUMNS;
        this.container.scrollTo(0, 0);
        this.draw();
    }

    /** Rows shown, with blank ones to type in below the last. More of those are added as the view comes near the end. */
    get rowTotal() {
        return this.editable ? this.sheet.rowCount + this.#blank : Math.max(1, this.sheet.rowCount);
    }

    /** Columns shown, with blank ones to type in after the last, as there are below the last row. */
    get columnTotal() {
        const { length } = this.sheet.columns;
        return this.editable ? Math.max(length, Math.min(MAX_COLUMNS, length + this.#blankColumns)) : length;
    }

    get selection() {
        const last = { row: this.rowTotal - 1, column: this.columnTotal - 1 };
        const [a, b] = [this.active, this.head];
        return {
            top: this.kind === 'columns' ? 0 : Math.min(a.row, b.row),
            bottom: this.kind === 'columns' ? Math.max(0, this.sheet.rowCount - 1) : Math.min(Math.max(a.row, b.row), last.row),
            left: this.kind === 'rows' ? 0 : Math.min(a.column, b.column),
            right: this.kind === 'rows' ? this.sheet.columns.length - 1 : Math.min(Math.max(a.column, b.column), last.column),
        };
    }

    select(active, head = active, kind = 'cells') {
        const clamp = ({ row, column }) => ({ row: Math.min(Math.max(0, row), this.rowTotal - 1), column: Math.min(Math.max(0, column), this.columnTotal - 1) });
        this.active = clamp(active);
        this.head = clamp(head);
        this.kind = kind;
        this.draw();
    }

    width(column) {
        return this.sheet.columns[column]?.width ?? COLUMN_WIDTH;
    }

    height(row) {
        return this.sheet.at(row)?.height ?? ROW_HEIGHT;
    }

    reveal({ row, column }) {
        const { clientHeight, clientWidth } = this.container;
        const frozenRows = Math.min(this.sheet.frozenRows, row);
        if (row >= this.sheet.frozenRows) {
            const index = row - this.sheet.frozenRows;
            const space = clientHeight - ROW_HEIGHT - sum(frozenRows, i => this.height(i)) - this.height(row) - 4;
            const first = Math.floor(this.#offset / ROW_HEIGHT);
            if (index <= first) {
                this.#scrollToOffset(index * ROW_HEIGHT);
            } else {
                let used = 0;
                let top = row;
                while (top > this.sheet.frozenRows && used + this.height(top - 1) <= space) {
                    used += this.height(--top);
                }
                if (top - this.sheet.frozenRows > first) {
                    this.#scrollToOffset((top - this.sheet.frozenRows) * ROW_HEIGHT);
                }
            }
        }
        if (column >= this.sheet.frozenColumns) {
            const frozen = sum(this.sheet.frozenColumns, i => this.width(i));
            const left = sum(column, i => this.width(i)) - frozen;
            const right = left + this.width(column) - (clientWidth - HEADER_WIDTH - frozen);
            if (this.container.scrollLeft > left) {
                this.container.scrollLeft = left;
            } else if (this.container.scrollLeft < right) {
                this.container.scrollLeft = right;
            }
        }
        this.draw();
    }

    /** Changes the sheet without moving what the reader is looking at or has selected. */
    keepPlace(change) {
        if (!this.sheet) {
            change();
            return;
        }
        const first = this.sheet.frozenRows + Math.floor(this.#offset / ROW_HEIGHT);
        const anchor = this.sheet.at(first);
        const held = [this.active, this.head].map(({ row, column }) => ({ row: this.sheet.at(row)?.id, column: this.sheet.columns[column]?.id }));
        change();
        const moved = anchor ? this.sheet.positionOf(anchor.id) : null;
        if (moved !== null && moved !== first && this.#offset > 0) {
            this.#scrollToOffset(this.#offset + (moved - first) * ROW_HEIGHT);
        }
        const place = (now, { row, column }) => ({
            row: Math.min(this.sheet.positionOf(row) ?? now.row, this.rowTotal - 1),
            column: Math.min(this.sheet.columnIndexes.get(column) ?? now.column, this.columnTotal - 1),
        });
        this.active = place(this.active, held[0]);
        this.head = place(this.head, held[1]);
        this.draw();
    }

    #measure() {
        const { clientHeight, clientWidth } = this.container;
        this.#limit = this.#lastOffset();
        this.#offset = Math.min(this.#offset, this.#limit);
        const full = Math.ceil(this.#limit) + clientHeight;
        const track = Math.min(full, MAX_TRACK);
        this.#ratio = track > clientHeight ? (full - clientHeight) / (track - clientHeight) : 1;
        this.track.style.height = `${track}px`;
        this.track.style.width = `${Math.max(clientWidth, HEADER_WIDTH + sum(this.columnTotal, i => this.width(i)))}px`;
        this.layer.style.width = `${clientWidth}px`;
        this.layer.style.height = `${clientHeight}px`;
    }

    /** The offset that puts the end of the last row at the bottom of the view, with rows as tall as they are known to be. */
    #lastOffset() {
        const { frozenRows } = this.sheet;
        let space = Math.max(ROW_HEIGHT, this.container.clientHeight - ROW_HEIGHT - sum(Math.min(frozenRows, this.rowTotal), i => this.height(i)));
        for (let row = this.rowTotal - 1; row >= frozenRows; row--) {
            const height = this.height(row);
            if (height >= space) {
                return (row - frozenRows + (height - space) / height) * ROW_HEIGHT;
            }
            space -= height;
        }
        return 0;
    }

    #scrollToOffset(offset) {
        this.#offset = Math.max(0, offset);
        this.#extend();
        this.#measure();
        this.container.scrollTop = this.#offset / this.#ratio;
        this.draw();
    }

    /** Adds blank rows when the view is near the last of them. Returns whether it did. */
    #extend() {
        const room = this.rowTotal - (this.#offset + this.container.clientHeight) / ROW_HEIGHT;
        if (!this.editable || room > EXTEND_WITHIN || this.#blank >= MAX_NEW_ROWS) {
            return false;
        }
        this.#blank = Math.min(MAX_NEW_ROWS, this.#blank + BLANK_ROWS);
        return true;
    }

    #extendColumns() {
        const { scrollLeft, scrollWidth, clientWidth } = this.container;
        if (scrollWidth - scrollLeft - clientWidth < EXTEND_WITHIN_COLUMNS * COLUMN_WIDTH && this.columnTotal < MAX_COLUMNS) {
            this.#blankColumns += BLANK_COLUMNS;
        }
    }

    #onScroll() {
        const offset = Math.min(Math.max(0, this.container.scrollTop * this.#ratio), this.#limit);
        // On a scaled track one pixel can be many rows: keep the exact place that a wheel turn or a jump asked for.
        if (Math.abs(offset - this.#offset) > this.#ratio) {
            this.#offset = offset;
        }
        if (this.#extend()) {
            this.#scrollToOffset(this.#offset);
        }
        this.#extendColumns();
        this.draw();
        this.onScroll();
    }

    #onWheel(event) {
        if (this.#ratio <= 1 || event.ctrlKey || Math.abs(event.deltaX) > Math.abs(event.deltaY)) {
            return;
        }
        event.preventDefault();
        const scale = event.deltaMode === 1 ? ROW_HEIGHT : event.deltaMode === 2 ? this.container.clientHeight : 1;
        this.#scrollToOffset(this.#offset + event.deltaY * scale);
        this.onScroll();
    }

    draw() {
        if (this.#frame === 0 && this.sheet) {
            this.#frame = requestAnimationFrame(() => {
                this.#frame = 0;
                this.drawNow();
            });
        }
    }

    drawNow() {
        const { sheet, container } = this;
        if (!sheet || container.clientHeight === 0) {
            return;
        }
        this.#measure();
        const hadFocus = this.layer.contains(document.activeElement) && document.activeElement.dataset.eSheetCell !== undefined;
        const columns = this.#columnsInView();
        const rows = this.#rowsInView();
        this.selected = this.preview ?? this.selection;
        this.layer.setAttribute('aria-rowcount', String(this.rowTotal + 1));
        this.layer.setAttribute('aria-colcount', String(this.columnTotal + 1));
        this.#drawHeader(columns);

        const wanted = new Set(rows.map(row => row.index));
        for (const [index, row] of this.#rows) {
            if (!wanted.has(index)) {
                this.#rows.delete(index);
                this.#pool.push(row);
            }
        }
        for (const row of rows) {
            let target = this.#rows.get(row.index);
            if (!target) {
                target = this.#pool.pop() ?? this.#newRow();
                this.#rows.set(row.index, target);
            }
            this.#drawRow(target, row, columns);
        }
        for (const row of this.#pool) {
            row.element.remove();
        }
        this.#pool.length = Math.min(this.#pool.length, 20);
        this.#drawHandle(rows, columns);
        if (hadFocus) {
            this.focus();
        }
        this.onDraw?.();
    }

    focus() {
        this.cellElement(this.active.row, this.active.column)?.focus({ preventScroll: true });
    }

    cellElement(row, column) {
        return this.#rows.get(row)?.cells.get(column) ?? null;
    }

    /** The cell, row header or column header at a point in the page. */
    hit(x, y) {
        const box = this.layer.getBoundingClientRect();
        const [left, top] = [x - box.left, y - box.top];
        const column = this.#columnsInView().find(c => left >= c.x && left < c.x + c.width && (c.frozen || left >= this.#frozenRight));
        const row = this.#rowsInView().find(r => top >= r.y && top < r.y + r.height && (r.frozen || top >= this.#frozenBottom));
        return { row: top < ROW_HEIGHT ? null : row?.index ?? null, column: left < HEADER_WIDTH ? null : column?.index ?? null };
    }

    #frozenRight = HEADER_WIDTH;
    #frozenBottom = ROW_HEIGHT;

    #columnsInView() {
        const { sheet, container } = this;
        const found = [];
        let x = HEADER_WIDTH;
        for (let index = 0; index < this.columnTotal; index++) {
            const width = this.width(index);
            const frozen = index < sheet.frozenColumns;
            if (index === sheet.frozenColumns) {
                this.#frozenRight = x;
                x -= container.scrollLeft;
            }
            if (frozen || index === this.active.column || (x + width > this.#frozenRight && x < container.clientWidth)) {
                found.push({ index, x, width, frozen });
            }
            x += width;
        }
        return found;
    }

    #rowsInView() {
        const { sheet, container } = this;
        const found = [];
        let y = ROW_HEIGHT;
        for (let index = 0; index < Math.min(sheet.frozenRows, this.rowTotal); index++) {
            found.push({ index, y, height: this.height(index), frozen: true });
            y += this.height(index);
        }
        this.#frozenBottom = y;
        const first = Math.min(sheet.frozenRows + Math.floor(this.#offset / ROW_HEIGHT), this.rowTotal - 1);
        y -= (this.#offset % ROW_HEIGHT) / ROW_HEIGHT * this.height(first);
        let index = first;
        for (; index < this.rowTotal && y < container.clientHeight; index++) {
            found.push({ index, y, height: this.height(index), frozen: false });
            y += this.height(index);
        }
        this.visible = { top: first, bottom: Math.max(first, index - 1) };
        // The focused cell stays in the page while it's scrolled out of view, or the keyboard would lose its place.
        if (!found.some(row => row.index === this.active.row)) {
            found.push({ index: this.active.row, y: this.active.row < first ? -this.height(this.active.row) - ROW_HEIGHT : container.clientHeight + ROW_HEIGHT, height: this.height(this.active.row), frozen: false });
        }
        return found;
    }

    #drawHeader(columns) {
        const cells = this.header.eCells ??= new Map();
        this.#recycle(this.header, cells, columns, () => {
            const cell = element('div', { eSheetHead: 'column' }, this.classes.headerCell);
            cell.setAttribute('role', 'columnheader');
            cell.append(document.createTextNode(''), element('span', { eSheetResize: 'column' }));
            return cell;
        });
        this.header.eCorner ??= this.header.appendChild(element('div', { eSheetHead: 'corner' }, this.classes.headerCell));
        for (const { index, x, width, frozen } of columns) {
            const cell = cells.get(index);
            place(cell, x, 0, width, ROW_HEIGHT, frozen);
            setText(cell.firstChild, columnName(index));
            cell.dataset.column = index;
            cell.setAttribute('aria-colindex', String(index + 2));
            cell.toggleAttribute('data-selected', index >= this.selected.left && index <= this.selected.right);
        }
        this.header.eCorner.style.cssText = `width:${HEADER_WIDTH}px;height:${ROW_HEIGHT}px;left:0;top:0`;
    }

    #newRow() {
        const row = element('div', { eSheetRow: '' }, this.classes.row);
        row.setAttribute('role', 'row');
        const header = element('div', { eSheetHead: 'row' }, this.classes.headerCell);
        header.setAttribute('role', 'rowheader');
        header.append(document.createTextNode(''), element('span', { eSheetResize: 'row' }));
        row.append(header);
        return { element: row, header, cells: new Map() };
    }

    #recycle(parent, cells, columns, create) {
        const wanted = new Set(columns.map(column => column.index));
        const spare = [];
        for (const [index, cell] of cells) {
            if (!wanted.has(index)) {
                cells.delete(index);
                spare.push(cell);
            }
        }
        for (const { index } of columns) {
            if (!cells.has(index)) {
                cells.set(index, spare.pop() ?? parent.appendChild(create()));
            }
        }
        spare.forEach(cell => cell.remove());
    }

    #drawRow(target, { index, y, height, frozen }, columns) {
        const { element: row, header, cells } = target;
        const data = this.sheet.at(index);
        row.style.cssText = `transform:translateY(${y}px);height:${height}px`;
        row.toggleAttribute('data-frozen', frozen);
        row.setAttribute('aria-rowindex', String(index + 2));
        if (data || index >= this.sheet.rowCount || !this.loads) {
            delete row.dataset.state;
        } else {
            row.dataset.state = 'loading';
        }
        setText(header.firstChild, String(index + 1));
        header.dataset.row = index;
        header.style.cssText = `width:${HEADER_WIDTH}px;height:${height}px;left:0;top:0`;
        header.toggleAttribute('data-selected', index >= this.selected.top && index <= this.selected.bottom);

        this.#recycle(row, cells, columns, () => {
            const cell = element('div', { eSheetCell: '' }, this.classes.cell);
            cell.setAttribute('role', 'gridcell');
            return cell;
        });
        for (const column of columns) {
            this.#drawCell(cells.get(column.index), data, index, column, height);
        }
        if (!row.isConnected) {
            this.layer.append(row);
        }
    }

    #drawCell(cell, data, row, { index, x, width, frozen }, height) {
        const id = this.sheet.columns[index]?.id;
        const content = data?.cells.get(id);
        const selected = row >= this.selected.top && row <= this.selected.bottom && index >= this.selected.left && index <= this.selected.right;
        const active = row === this.active.row && index === this.active.column;
        const by = data && id ? this.taken(`${this.sheet.id}/${data.id}/${id}`) : null;
        place(cell, x, 0, width, height, frozen);
        const key = [content?.v, content?.e, content?.f && !content.fresh, content?.s && JSON.stringify(content.s), selected, active, by, row, index].join('\u0001');
        if (cell.eDrawn === key) {
            return;
        }
        cell.eDrawn = key;
        cell.textContent = this.format.display(content);
        cell.setAttribute('aria-colindex', String(index + 2));
        cell.setAttribute('aria-selected', String(selected));
        cell.tabIndex = active ? 0 : -1;
        const format = content?.s;
        const align = alignment(content);
        align ? cell.dataset.align = align : delete cell.dataset.align;
        for (const [name, on] of [['active', active], ['selected', selected], ['stale', content?.f && !content.fresh], ['bold', format?.bold], ['italic', format?.italic], ['underline', format?.underline]]) {
            cell.toggleAttribute(`data-${name}`, Boolean(on));
        }
        by ? cell.dataset.taken = by : delete cell.dataset.taken;
        cell.title = by ?? '';
        cell.style.color = format?.color ?? '';
        cell.style.backgroundColor = selected ? '' : format?.fill ?? '';
    }

    #drawHandle(rows, columns) {
        const { bottom, right } = this.selection;
        const row = rows.find(r => r.index === bottom);
        const column = columns.find(c => c.index === right);
        const inView = this.editable && !this.preview && this.kind === 'cells' && row && column && (row.frozen || row.y + row.height > this.#frozenBottom) && (column.frozen || column.x + column.width > this.#frozenRight);
        this.handle.hidden = !inView;
        if (inView) {
            this.handle.style.transform = `translate(${column.x + column.width - 5}px, ${row.y + row.height - 5}px)`;
        }
    }
}

function element(tag, data, classes) {
    const created = document.createElement(tag);
    Object.assign(created.dataset, data);
    if (classes) {
        created.className = classes;
    }
    return created;
}

function place(cell, x, y, width, height, frozen) {
    const style = `${x} ${y} ${width} ${height}`;
    if (cell.ePlace !== style) {
        cell.ePlace = style;
        cell.style.transform = `translate(${x}px, ${y}px)`;
        cell.style.width = `${width}px`;
        cell.style.height = `${height}px`;
    }
    cell.toggleAttribute('data-frozen', frozen);
}

function setText(node, text) {
    if (node.data !== text) {
        node.data = text;
    }
}

function sum(count, value) {
    let total = 0;
    for (let i = 0; i < count; i++) {
        total += value(i);
    }
    return total;
}
