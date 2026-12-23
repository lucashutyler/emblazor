import { actionForm } from '../core/action.js';
import { chunk } from '../core/chunk.js';
import { confirmAction } from '../core/confirm.js';
import { DocumentShell, download, fill } from '../core/document-shell.js';
import { onClipboard, slot } from '../core/dom.js';
import { button, chooseFile, openMenu, toolbarKeys } from '../core/editor-ui.js';
import { LiveDocument, randomId } from '../core/live-document.js';
import { fromR1C1, MARKER, readHtml, readText, write as writeClipboard } from './spreadsheet/clipboard.js';
import { field as csvField } from './spreadsheet/csv.js';
import { CellFormat } from './spreadsheet/format.js';
import { GridView, MAX_COLUMNS, MAX_NEW_ROWS, ROW_HEIGHT } from './spreadsheet/grid-view.js';
import { contentOf, WorkbookModel } from './spreadsheet/model.js';
import { columnName, followMoved, shift, shiftedColumns, shiftedReferences, shownColumns, shownReferences, shrinkRanges, toShown, toStored } from './spreadsheet/references.js';

const OVERSCAN_ROWS = 100;
const MAX_RANGE_CELLS = 20000;
const SETTLE = 150;
const RETRY_WAIT = 1000;
const MAX_RETRY_WAIT = 30000;
const LARGE_SAVE_WAIT = 60000;
const MAX_EDIT_CELLS = 100000;
const CELLS_PER_OPERATION = 2000;
const MAX_FILE = 100 * 1024 * 1024;
const EXPORT_ROWS = 2000;

export function init(root) {
    return new Spreadsheet(root);
}

class Spreadsheet {
    #editing = null;
    #abort = new AbortController();
    #mirror = [];
    #local = false;
    #cut = null;
    #copied = null;
    #reading = null;
    #settle = 0;
    #lastTop = 0;
    #importing = false;
    #toldPreview = false;
    #pasteValues = false;

    constructor(root) {
        this.root = root;
        this.text = JSON.parse(root.dataset.eText);
        this.classes = JSON.parse(root.dataset.eClasses);
        const data = JSON.parse(slot(root, 'data').textContent);
        this.readOnly = root.hasAttribute('data-e-readonly');
        this.preview = document.querySelector('[data-e-static-preview]') !== null;
        this.format = new CellFormat(root.dataset.eLanguage, root.dataset.eCurrency);
        this.model = new WorkbookModel(data.sheets);
        this.bar = slot(root, 'formula');
        this.shell = new DocumentShell(root, { text: this.text, buttonClass: this.classes.button, readOnly: this.readOnly });
        this.worker = new Worker(new URL('./spreadsheet/worker.js', import.meta.url), { type: 'module' });
        this.worker.onmessage = ({ data: message }) => this.#onEngine(message);
        this.#send({ type: 'open', sheets: data.sheets });

        this.view = new GridView(slot(root, 'grid'), {
            classes: this.classes,
            format: this.format,
            editable: !this.readOnly,
            loads: !this.preview,
            taken: target => this.live?.others.get(target) ?? null,
            onScroll: () => this.#onScroll(),
        });
        this.live = new LiveDocument({
            form: actionForm(root),
            documentId: root.dataset.eDocument,
            revision: data.revision,
            readOnly: this.readOnly,
            preview: this.preview,
            strings: this.text,
            tool: this.#tool(),
        });

        this.#place(data, true);
        data.more?.forEach(range => this.#place(range, true));
        this.view.layer.setAttribute('aria-label', root.getAttribute('aria-label') ?? '');
        this.update();
        this.#open(this.model.sheet(data.sheet));
        if (data.top > 0) {
            this.view.select({ row: data.top, column: 0 });
            this.view.reveal({ row: data.top, column: 0 });
        }
        this.view.onDraw = () => this.#onDraw();
        this.#listen();
        this.#drawTabs();
        this.#load();
    }

    update() {
        slot(this.root, 'app').hidden = false;
        slot(this.root, 'static').hidden = true;
        this.view.draw();
    }

    dispose() {
        this.live.dispose();
        this.view.dispose();
        this.worker.terminate();
        this.#abort.abort();
        clearTimeout(this.#settle);
        this.menu?.remove();
    }

    get sheet() {
        return this.view.sheet;
    }

    // ── Model, engine and saving ──

    #tool() {
        const { model } = this;
        return {
            merge: WorkbookModel.merge,
            read: key => model.read(key),
            write: (key, value) => {
                model.write(key, value);
                this.#queueMirror({ type: 'write', units: [{ key, value }], edited: this.#local });
            },
            explode: op => model.explode(op),
            implode: units => model.implode(units),
            invert: op => model.invert(op),
            removes: op => model.removes(op),
            apply: (op, { foreign = false } = {}) => {
                if (op.op === 'checkout' || op.op === 'checkin') {
                    return;
                }
                this.#queueMirror({ type: 'apply', op, edited: this.#local });
                if (op.op === 'results') {
                    model.apply(op, key => !foreign || (!this.live.hasUnsaved(key) && !this.#cellAt(key)?.fresh));
                    return;
                }
                this.view.keepPlace(() => model.apply(op));
                if (!model.sheets.includes(this.sheet)) {
                    this.#open(model.sheets[0]);
                }
                this.#drawTabs();
            },
            checkOut: target => cellOperation('checkout', target),
            checkIn: target => cellOperation('checkin', target),
            targetOf: op => `${op.sheet}/${op.row}/${op.column}`,
            reload: () => this.#reload(),
            changed: () => this.#onChanged(),
            state: (name, message) => this.shell.state(name, message),
            editable: on => this.#onEditable(on),
            checkouts: () => this.view.draw(),
            taken: (target, by) => this.#onTaken(target, by),
            lost: items => this.shell.listLost(this.#describeLost(items)),
            refused: message => this.shell.refuse(message, () => this.#exportNative(true)),
        };
    }

    #cellAt(key) {
        const [sheet, row, column] = key.split('/');
        return this.model.sheet(sheet)?.rows.get(row)?.cells.get(column) ?? null;
    }

    #send(message) {
        this.worker.postMessage(message);
    }

    // Writes go to the worker together, in the order they were made among other changes.
    #queueMirror(message) {
        const last = this.#mirror.at(-1);
        if (message.type === 'write' && last?.type === 'write' && last.edited === message.edited) {
            last.units.push(...message.units);
            return;
        }
        if (this.#mirror.push(message) === 1) {
            queueMicrotask(() => this.#mirror.splice(0).forEach(item => this.#send(item)));
        }
    }

    /** Makes a change of this tab's own. Returns false when editing has stopped. */
    edit(operations, options) {
        this.#local = true;
        const done = this.live.edit(operations, options);
        this.#local = false;
        if (done) {
            this.#onChanged();
        }
        return done;
    }

    #revert(step) {
        this.#local = true;
        const result = step();
        this.#local = false;
        if (result?.skipped) {
            this.shell.tell(this.text.undoSkipped);
        }
        this.#onChanged();
    }

    #onChanged() {
        this.#drawTabs();
        this.view.draw();
        if (!this.live?.hasUnsavedStructure) {
            this.#load();
        }
    }

    #onEditable(on) {
        this.view?.layer.setAttribute('aria-readonly', String(!on));
        this.root.toggleAttribute('data-paused', !on && !this.readOnly);
        for (const control of slot(this.root, 'toolbar')?.querySelectorAll('button, select, input') ?? []) {
            control.disabled = !on;
        }
        this.bar.readOnly = !on;
        if (on && this.#editing?.commit) {
            this.#commit(this.#editing.commit);
        }
    }

    #onEngine(message) {
        if (message.type === 'results') {
            this.#takeResults(message);
        } else if (message.type === 'need') {
            void this.#readInput(message);
        } else if (message.type === 'total') {
            void this.#readTotal(message);
        } else if (message.type === 'locate') {
            void this.#locate(message);
        }
    }

    #takeResults({ results, edited }) {
        const changed = new Map();
        for (const [sheetId, rowId, column, { f, v, e }] of results) {
            const cell = this.model.sheet(sheetId)?.rows.get(rowId)?.cells.get(column);
            if (cell?.f !== f) {
                continue;
            }
            const differs = (cell.v ?? null) !== v || (cell.e ?? null) !== e;
            Object.assign(cell, { v, e, fresh: true });
            if (differs && edited) {
                if (!changed.has(sheetId)) {
                    changed.set(sheetId, []);
                }
                changed.get(sheetId).push([rowId, column, { f, v, ...(e ? { e } : {}) }]);
            }
        }
        for (const [sheet, cells] of changed) {
            this.live.edit(chunk(cells, CELLS_PER_OPERATION).map(part => ({ op: 'results', sheet, cells: part })), { undoable: false });
        }
        this.view.draw();
    }

    /** Formulas wait for what the engine asked for, so it is asked for until there's an answer. Null when there can't be. */
    async #readForEngine(action, fields) {
        for (let wait = RETRY_WAIT; !this.preview && !this.#abort.signal.aborted; wait = Math.min(wait * 2, MAX_RETRY_WAIT)) {
            const ready = action === 'aggregate' ? this.live.isSaved : !this.live.hasUnsavedStructure;
            const data = ready || await this.live.flush() ? await this.live.request(action, fields()) : null;
            if (data && !this.live.hasUnsavedStructure) {
                return data;
            }
            await new Promise(resolve => setTimeout(resolve, wait));
        }
        return null;
    }

    async #locate({ sheet, row }) {
        const data = await this.#readForEngine('range', () => ({ 'e.sheet': sheet, 'e.anchor': row, 'e.before': 0, 'e.count': 1 }));
        if (data?.rows?.[0]?.id === row) {
            this.#place(data, false);
        }
        this.#queueMirror({ type: 'located', sheet, row });
    }

    async #readInput({ sheet, from, to }) {
        for (let top = from; top <= to && this.model.sheet(sheet);) {
            const count = Math.min(to - top + 1, this.#rowsPerRead(this.model.sheet(sheet)));
            const data = await this.#readForEngine('range', () => ({ 'e.sheet': sheet, 'e.top': top, 'e.count': count }));
            if (!data?.rows?.length) {
                return;
            }
            this.#place(data, false);
            top += data.rows.length;
        }
    }

    // The store adds up what it has, so what was typed here has to be saved first.
    async #readTotal({ key, token, sheet, top, bottom, columns }) {
        const ends = [await this.#rowIdAt(sheet, top), await this.#rowIdAt(sheet, bottom)];
        const data = ends.every(Boolean)
            ? await this.#readForEngine('aggregate', () => ({ 'e.sheet': sheet, 'e.first': ends[0], 'e.last': ends[1], 'e.columns': columns.join(' ') }))
            : null;
        this.#send({ type: 'total', key, token, total: data?.aggregate ?? null });
    }

    async #rowIdAt(sheetId, position) {
        if (!this.model.sheet(sheetId)?.at(position)) {
            this.#place(await this.#readForEngine('range', () => ({ 'e.sheet': sheetId, 'e.top': position, 'e.count': 1 })) ?? {}, false);
        }
        return this.model.sheet(sheetId)?.at(position)?.id ?? null;
    }

    // ── Reading rows as they come near ──

    #rowsPerRead(sheet) {
        return Math.max(1, Math.floor(MAX_RANGE_CELLS / sheet.columns.length));
    }

    #place(data, viewed) {
        const sheet = this.model.sheet(data.sheet);
        if (!sheet || !data.rows) {
            return;
        }
        sheet.rowCount = data.rowCount;
        for (const [id, positions] of Object.entries(data.positions ?? {})) {
            this.model.sheet(id)?.remember(positions);
            this.#queueMirror({ type: 'remember', sheet: id, positions });
        }
        sheet.place(data.top, data.rows, (key, value) => this.live.settleRead(key, value));
        sheet.trim(row => !this.#isHeld(sheet, row));
        const rows = data.rows.map(({ id }) => [id, Object.fromEntries([...sheet.rows.get(id)?.cells ?? []].map(([column, cell]) => [column, contentOf(cell)]).filter(([, cell]) => cell))]);
        this.#queueMirror({ type: 'place', sheet: sheet.id, top: data.top, rows, viewed, rowCount: data.rowCount });
        this.view.draw();
    }

    #isHeld(sheet, row) {
        return sheet.columns.some(column => this.live.hasUnsaved(`${sheet.id}/${row.id}/${column.id}`)) || this.#editing?.target?.startsWith(`${sheet.id}/${row.id}/`);
    }

    #onScroll() {
        if (this.#settle) {
            return;
        }
        this.#settle = setTimeout(() => {
            this.#settle = 0;
            const { top, bottom } = this.view.visible;
            const moved = Math.abs(top - this.#lastTop);
            this.#lastTop = top;
            if (moved > (bottom - top + 1) * 1.5) {
                this.#onScroll();
            } else {
                this.#load();
            }
        }, SETTLE);
    }

    /** Refills the rows around the view once fewer than a screen of them is left on either side. */
    async #load() {
        const { sheet } = this;
        if (!sheet || sheet.rowCount === 0) {
            return;
        }
        const { top, bottom } = this.view.visible;
        const screen = bottom - top + 1;
        const last = sheet.rowCount - 1;
        const missing = (from, to) => firstMissing(sheet, Math.max(0, from), Math.min(to, last));
        const inner = missing(top, bottom) ?? missing(top - screen, bottom + screen) ?? missing(0, sheet.frozenRows - 1);
        if (inner === null) {
            return;
        }
        if (this.preview) {
            if (!this.#toldPreview) {
                this.#toldPreview = true;
                this.shell.tell(this.text.previewRowsMissing);
            }
            return;
        }
        if (this.live.hasUnsavedStructure) {
            void this.live.flush();
            return;
        }
        if (this.#reading) {
            if (this.#reading.sheet === sheet && this.#reading.from <= bottom + screen && this.#reading.to >= top - screen) {
                this.#reading.again = true;
                return;
            }
            this.#reading.abort.abort();
        }

        const size = Math.min(Math.max(OVERSCAN_ROWS, 3 * screen), this.#rowsPerRead(sheet));
        const spare = Math.max(0, size - screen);
        const down = inner >= top;
        let from = Math.max(0, top - Math.ceil(spare * (down ? 0.25 : 0.75)));
        if (inner < from || inner >= from + size) {
            from = inner;
        }
        from = missing(from, from + size - 1) ?? from;
        let to = Math.min(from + size - 1, last);
        while (to > from && sheet.at(to)) {
            to--;
        }

        const reading = this.#reading = { sheet, from, to, abort: new AbortController(), again: false };
        const data = await this.live.request('range', { 'e.sheet': sheet.id, 'e.top': from, 'e.count': to - from + 1 }, { signal: reading.abort.signal });
        if (this.#reading !== reading) {
            return;
        }
        this.#reading = null;
        if (data && !this.live.hasUnsavedStructure) {
            this.#place(data, true);
            this.#load();
        } else if (!data && !this.#abort.signal.aborted) {
            setTimeout(() => this.#load(), 2000);
        }
    }

    /** Drops what was read and reads the view again, keeping the place and whatever isn't saved. */
    async #reload() {
        const { sheet } = this;
        const { top, bottom } = this.view.visible;
        const anchorRow = sheet.at(top);
        this.#reading?.abort.abort();
        this.#reading = null;
        const count = Math.min(Math.max(OVERSCAN_ROWS, 3 * (bottom - top + 1)), this.#rowsPerRead(sheet));
        const before = Math.min(top, Math.floor(count / 4));
        const data = await this.live.request('range', {
            'e.sheet': sheet.id,
            ...(anchorRow ? { 'e.anchor': anchorRow.id, 'e.before': before } : { 'e.top': Math.max(0, top - before) }),
            'e.count': count,
            'e.header': '1',
        });
        if (!data || this.live.hasUnsavedStructure) {
            return false;
        }
        this.view.keepPlace(() => {
            if (data.sheets) {
                this.model.adopt(data.sheets);
                this.#queueMirror({ type: 'reset', sheets: data.sheets });
            }
            for (const each of this.model.sheets) {
                each.clear(row => !this.#isHeld(each, row));
                // What's held has an unknown place until it's read again.
                each.rows.forEach(row => each.byPosition.delete(row.position));
            }
            this.#place(data, true);
        });
        if (!this.model.sheets.includes(sheet)) {
            this.#open(this.model.sheets[0]);
        }
        this.#drawTabs();
        this.#load();
    }

    /** Loads the rows at these positions, and makes the ones below the end. Resolves to false when they can't be had. */
    async #ensureRows(sheet, positions) {
        const last = positions.reduce((a, b) => Math.max(a, b), -1);
        for (const position of [...positions, ...(last >= sheet.rowCount && sheet.rowCount > 0 ? [sheet.rowCount - 1] : [])].sort((a, b) => a - b)) {
            if (position < 0 || position >= sheet.rowCount || sheet.at(position)) {
                continue;
            }
            if (this.preview) {
                return false;
            }
            if (this.live.hasUnsavedStructure && !await this.live.flush()) {
                return false;
            }
            const data = await this.live.request('range', { 'e.sheet': sheet.id, 'e.top': position, 'e.count': this.#rowsPerRead(sheet) });
            if (!data) {
                this.shell.tell(this.text.loadFailed);
                return false;
            }
            this.#place(data, false);
        }
        if (last < sheet.rowCount) {
            return true;
        }
        const missing = last - sheet.rowCount + 1;
        if (missing > MAX_NEW_ROWS) {
            return false;
        }
        for (const ids of chunk(Array.from({ length: missing }, () => randomId()), 5000)) {
            const after = sheet.at(sheet.rowCount - 1)?.id;
            if (!this.edit([{ op: 'insertRows', sheet: sheet.id, ...(after ? { after } : {}), at: sheet.rowCount, rows: ids }], { undoable: false })) {
                return false;
            }
        }
        return true;
    }

    // ── Drawing around the grid ──

    #open(sheet) {
        this.#closeEditor();
        this.view.show(sheet);
        this.#drawTabs();
        if (this.live) {
            this.#load();
        }
    }

    #onDraw() {
        const { row, column } = this.view.active;
        const { top, bottom, left, right } = this.view.selection;
        const name = `${columnName(left)}${top + 1}`;
        slot(this.root, 'cell-name').textContent = top === bottom && left === right ? name : `${name}:${columnName(right)}${bottom + 1}`;
        if (!this.#editing && document.activeElement !== this.bar) {
            this.bar.value = this.#editText(this.sheet.cell(row, column));
        }
        const format = this.sheet.cell(row, column)?.s;
        const pressed = { bold: format?.bold, italic: format?.italic, underline: format?.underline, left: format?.align === 'left', center: format?.align === 'center', right: format?.align === 'right' };
        for (const [command, on] of Object.entries(pressed)) {
            this.root.querySelector(`button[data-e-command="${command}"]`)?.setAttribute('aria-pressed', String(Boolean(on)));
        }
        const number = this.root.querySelector('select[data-e-command="number"]');
        if (number && document.activeElement !== number) {
            number.value = format?.number ?? '';
        }
        this.#placeEditor();
    }

    #editText(cell) {
        return cell?.f ? toShown(cell.f, this.model, this.sheet) : this.format.editable(cell);
    }

    #drawTabs() {
        const tabs = slot(this.root, 'tabs');
        const key = JSON.stringify([this.model.sheets.map(sheet => [sheet.id, sheet.name]), this.sheet?.id]);
        if (tabs.eDrawn === key || tabs.querySelector('input')) {
            return;
        }
        tabs.eDrawn = key;
        const focused = tabs.contains(document.activeElement);
        // The add button isn't a tab, so it sits beside the tab list rather than in it.
        const list = document.createElement('div');
        list.setAttribute('role', 'tablist');
        list.setAttribute('aria-label', this.text.sheets);
        list.append(...this.model.sheets.map(sheet => {
            const tab = button(sheet.name, this.classes.tab, () => this.#open(sheet));
            const open = sheet === this.sheet;
            tab.setAttribute('role', 'tab');
            tab.setAttribute('aria-selected', String(open));
            tab.tabIndex = open ? 0 : -1;
            tab.dataset.eSheet = sheet.id;
            tab.addEventListener('dblclick', () => this.#renameSheet(sheet));
            return tab;
        }));
        tabs.replaceChildren(list);
        if (!this.readOnly) {
            const add = button('+', this.classes.tab, () => this.#addSheet());
            add.setAttribute('aria-label', this.text.addSheet);
            add.title = this.text.addSheet;
            tabs.append(add);
        }
        if (focused) {
            tabs.querySelector('[aria-selected="true"]')?.focus();
        }
    }

    /** One line for each cell, whether its content, its format or both were lost. */
    #describeLost(items) {
        const lines = new Map();
        for (const item of items) {
            const { name, content } = this.#describe(item);
            const line = lines.get(name);
            lines.set(name, { name, content: line?.content || content, why: line?.why ?? item.why });
        }
        return [...lines.values()];
    }

    #describe({ key, value, op }) {
        if (!key) {
            return { name: this.model.sheet(op.sheet)?.name ?? this.text.sheet, content: op.rows ? this.text.deleteRows : op.columns ? this.text.deleteColumns : '' };
        }
        const [sheetId, rowId, columnId] = key.split('/');
        const sheet = this.model.sheet(sheetId);
        const [row, column] = [sheet?.positionOf(rowId), sheet?.columnIndexes.get(columnId?.replace('#f', ''))];
        const name = sheet && typeof row === 'number' && column !== undefined ? `${sheet.name} ${columnName(column)}${row + 1}` : sheet?.name ?? this.text.sheet;
        const content = key.endsWith('#f') || rowId.startsWith('#') || columnId?.startsWith('#') || columnId === undefined ? '' : value?.f && sheet ? toShown(value.f, this.model, sheet) : this.format.display(value);
        return { name, content };
    }

    // ── Editing one cell ──

    #openEditor({ text = null, inBar = false } = {}) {
        if (this.#editing || !this.live.isEditable) {
            return;
        }
        const { row, column } = this.view.active;
        const { sheet } = this;
        const data = sheet.at(row);
        if (!data && row < sheet.rowCount) {
            return;
        }
        const columnId = sheet.columns[column]?.id ?? null;
        const target = data && columnId ? `${sheet.id}/${data.id}/${columnId}` : null;
        const by = target && this.live.others.get(target);
        if (by) {
            this.shell.tell(fill(this.text.takenBy, by));
            return;
        }
        const original = this.#editText(sheet.cell(row, column));
        const input = document.createElement('textarea');
        input.className = this.classes.editor;
        input.dataset.eSheetEditor = '';
        input.rows = 1;
        input.setAttribute('aria-label', `${columnName(column)}${row + 1}`);
        input.value = text ?? original;
        this.#editing = { sheet, rowId: data?.id ?? null, row, column, columnId, target, original, input, commit: null, typed: text !== null };
        if (target) {
            this.live.checkOut(target);
        }
        this.view.layer.append(input);
        this.#placeEditor();
        input.addEventListener('input', () => this.#onEditorInput(input.value));
        input.addEventListener('keydown', event => this.#onEditorKey(event));
        input.addEventListener('blur', () => this.#onEditorBlur());
        if (inBar) {
            this.bar.value = input.value;
        } else {
            input.focus({ preventScroll: true });
            input.setSelectionRange(input.value.length, input.value.length);
            this.bar.value = input.value;
        }
    }

    #onEditorInput(value) {
        if (!this.#editing) {
            return;
        }
        if (document.activeElement === this.bar) {
            this.#editing.input.value = value;
        } else {
            this.bar.value = value;
        }
        if (this.#editing.target) {
            this.live.touch(this.#editing.target);
        }
        this.#placeEditor();
    }

    #placeEditor() {
        const editing = this.#editing;
        if (!editing || editing.sheet !== this.sheet) {
            return;
        }
        if (editing.rowId) {
            editing.row = this.sheet.positionOf(editing.rowId) ?? editing.row;
        }
        const cell = this.view.cellElement(editing.row, editing.column);
        if (!cell) {
            return;
        }
        const box = cell.getBoundingClientRect();
        const layer = this.view.layer.getBoundingClientRect();
        const { style } = editing.input;
        style.transform = `translate(${box.left - layer.left}px, ${box.top - layer.top}px)`;
        style.width = `${box.width}px`;
        style.height = `${Math.max(box.height, ROW_HEIGHT)}px`;
        style.width = `${Math.min(Math.max(box.width, editing.input.scrollWidth + 4), Math.max(box.width, layer.right - box.left))}px`;
        style.height = `${Math.min(Math.max(box.height, editing.input.scrollHeight + 4), Math.max(box.height, layer.bottom - box.top))}px`;
    }

    #onEditorKey(event) {
        if (event.isComposing) {
            return;
        }
        const moves = { Enter: event.shiftKey ? [-1, 0] : [1, 0], Tab: event.shiftKey ? [0, -1] : [0, 1] };
        // Typing over a cell and pressing an arrow moves on, as in other spreadsheets; after F2 arrows move the caret.
        if (this.#editing?.typed && event.target !== this.bar && !this.#editing.input.value.startsWith('=')) {
            Object.assign(moves, { ArrowUp: [-1, 0], ArrowDown: [1, 0], ArrowLeft: [0, -1], ArrowRight: [0, 1] });
        }
        event.stopPropagation();
        if (event.key === 'Escape') {
            event.preventDefault();
            this.#cancelEditor();
        } else if (event.key === 'Enter' && event.altKey && event.target !== this.bar) {
            event.preventDefault();
            this.#editing.input.setRangeText('\n', this.#editing.input.selectionStart, this.#editing.input.selectionEnd, 'end');
            this.#onEditorInput(this.#editing.input.value);
        } else if (moves[event.key]) {
            event.preventDefault();
            void this.#commit({ move: moves[event.key] });
        }
    }

    #onEditorBlur() {
        // Wait for the focus to land: the formula bar edits the same cell.
        setTimeout(() => {
            const editing = this.#editing;
            if (editing && !editing.commit && document.activeElement !== this.bar && document.activeElement !== editing.input && document.hasFocus()) {
                void this.#commit({ move: null });
            }
        });
    }

    #cancelEditor() {
        const { target } = this.#editing;
        this.#closeEditor();
        if (target) {
            this.live.checkIn(target);
        }
        this.view.draw();
        this.#focusGrid();
    }

    #closeEditor() {
        const editing = this.#editing;
        this.#editing = null;
        editing?.input.remove();
    }

    async #commit(commit) {
        const editing = this.#editing;
        if (!editing || editing.busy) {
            return;
        }
        if (editing.taken) {
            this.#closeEditor();
            this.#focusGrid();
            return;
        }
        editing.commit = commit;
        if (!this.live.isEditable) {
            return;
        }
        const text = editing.input.value;
        const { sheet, target, row, column } = editing;
        if (text !== editing.original) {
            editing.busy = true;
            const content = await this.#toContent(text, sheet);
            if ((!editing.columnId && !this.#ensureColumns(sheet, column + 1)) || (!editing.rowId && !await this.#ensureRows(sheet, [row]))) {
                editing.busy = false;
                return;
            }
            editing.busy = false;
            if (!this.live.isEditable) {
                return;
            }
            const rowId = editing.rowId ?? sheet.at(row)?.id;
            const columnId = editing.columnId ?? sheet.columns[column]?.id;
            if (rowId && sheet.rows.has(rowId) && sheet.columnIndexes.has(columnId)) {
                const before = sheet.rows.get(rowId).cells.get(columnId);
                const { s, ...value } = content;
                const wire = s && !before?.s?.number ? { ...value, s: { ...before?.s, ...s } } : value;
                const lapsed = target && this.live.hasLapsed(target) ? this.live.openedAt(target) : null;
                const checkIn = target ? this.live.checkIn(target, { send: false }) : null;
                this.edit([{ op: 'cells', sheet: sheet.id, cells: [[rowId, columnId, plain(wire)]] }, ...(checkIn ? [checkIn] : [])], { guardFrom: lapsed });
            }
        } else if (target) {
            this.live.checkIn(target);
        }
        if (this.#editing !== editing) {
            return;
        }
        const hadFocus = this.root.contains(document.activeElement) || document.activeElement === document.body;
        this.#closeEditor();
        if (commit.move) {
            const [down, across] = commit.move;
            this.view.select({ row: row + down, column: column + across });
            this.view.reveal(this.view.active);
        }
        this.view.draw();
        if (hadFocus && commit.move) {
            this.#focusGrid();
        }
    }

    /** Typed text as a cell: a formula with its references resolved, which may need rows from elsewhere, or a value. */
    async #toContent(text, sheet) {
        if (!text.startsWith('=') || text.trim() === '=') {
            return this.format.parse(text);
        }
        const bySheet = new Map();
        for (const { sheet: target, row } of shownReferences(text, this.model, sheet)) {
            if (target) {
                bySheet.set(target, [...(bySheet.get(target) ?? []), row]);
            }
        }
        this.#ensureReferred(shownColumns(text, this.model, sheet));
        for (const [target, rows] of bySheet) {
            await this.#ensureRows(target, rows);
        }
        return { v: null, f: toStored(text, this.model, sheet) };
    }

    #onTaken(target, by) {
        if (this.#editing?.target !== target) {
            return;
        }
        this.#editing.taken = true;
        this.#editing.input.readOnly = true;
        this.shell.tell(fill(this.text.takenBy, by ?? this.text.someone));
    }

    #focusGrid() {
        this.view.drawNow();
        this.view.focus();
    }

    // ── Changing many cells ──

    /** The rows of the selection, or null with a notice when there are too many to change at once. */
    async #selectedRows({ create = false, cells = true } = {}) {
        const { sheet } = this;
        const { top, left, right } = this.view.selection;
        const bottom = create ? this.view.selection.bottom : Math.min(this.view.selection.bottom, sheet.rowCount - 1);
        const width = cells ? right - left + 1 : 1;
        const limit = cells ? MAX_EDIT_CELLS : 10000;
        if ((bottom - top + 1) * width > limit) {
            this.shell.tell(fill(this.text.pasteTooBig, limit.toLocaleString(this.format.language)));
            return null;
        }
        const positions = range(top, bottom);
        return await this.#ensureRows(sheet, positions) ? positions.map(position => sheet.at(position)) : null;
    }

    #selectedColumns() {
        const { left, right } = this.view.selection;
        return this.sheet.columns.slice(left, right + 1);
    }

    async #changeFormat(change) {
        const { sheet } = this;
        const create = this.view.kind === 'cells';
        const { right } = this.view.selection;
        const rows = await this.#selectedRows({ create });
        if (rows?.length && create && !this.#ensureColumns(sheet, right + 1)) {
            return;
        }
        const columns = this.#selectedColumns();
        const units = rows?.flatMap(row => columns.map(({ id }) => {
            const format = Object.fromEntries(Object.entries(change({ ...row.cells.get(id)?.s })).filter(([, value]) => value !== undefined && value !== false && value !== null));
            return { key: `${sheet.id}/${row.id}/${id}#f`, value: Object.keys(format).length > 0 ? format : null };
        }));
        if (units?.length) {
            this.edit(split(this.model.implode(units)));
        }
    }

    async #clearCells() {
        const columns = this.#selectedColumns();
        const rows = await this.#selectedRows();
        const cells = rows?.flatMap(row => columns.filter(({ id }) => contentOf(row.cells.get(id))).map(({ id }) => [row.id, id, null]));
        if (cells?.length) {
            this.edit(split([{ op: 'cells', sheet: this.sheet.id, cells }]));
        }
    }

    async #insertRows(below) {
        const { sheet } = this;
        const { top, bottom } = this.view.selection;
        const count = Math.min(bottom - top + 1, 1000);
        const position = below ? bottom + 1 : top;
        if (!await this.#ensureRows(sheet, position > 0 ? [position - 1] : [])) {
            return;
        }
        const after = sheet.at(position - 1)?.id;
        if (this.edit([{ op: 'insertRows', sheet: sheet.id, ...(after ? { after } : {}), at: position, rows: Array.from({ length: count }, () => randomId()) }], { urgent: true })) {
            this.view.select({ row: position, column: 0 }, { row: position + count - 1, column: 0 }, 'rows');
        }
    }

    async #deleteRows() {
        const { sheet } = this;
        const rows = await this.#selectedRows({ cells: false });
        if (!rows?.length) {
            return;
        }
        const ids = new Set(rows.map(row => row.id));
        const repaired = this.#repairFormulas(sheet, ids, new Set());
        if (this.edit([...repaired, { op: 'deleteRows', sheet: sheet.id, rows: [...ids] }], { urgent: true, group: repaired.length > 0 })) {
            this.view.select({ row: this.view.selection.top, column: this.view.active.column });
        }
    }

    #insertColumns(right) {
        const { left, right: last } = this.view.selection;
        const position = right ? last + 1 : left;
        if (!this.#ensureColumns(this.sheet, position)) {
            return;
        }
        const after = this.sheet.columns[position - 1]?.id;
        const columns = Array.from({ length: last - left + 1 }, () => randomId());
        if (this.edit([{ op: 'insertCols', sheet: this.sheet.id, ...(after ? { after } : {}), at: position, columns }], { urgent: true })) {
            this.view.select({ row: 0, column: position }, { row: 0, column: position + columns.length - 1 }, 'columns');
        }
    }

    async #deleteColumns() {
        const { sheet } = this;
        const ids = this.#selectedColumns().map(column => column.id);
        if (ids.length === 0 || ids.length === sheet.columns.length) {
            return;
        }
        const undoable = sheet.rows.size === sheet.rowCount;
        if (!undoable && !await confirmAction({ title: this.text.deleteColumns, message: this.text.deleteColumnsMessage, danger: true })) {
            return;
        }
        const repaired = this.#repairFormulas(sheet, new Set(), new Set(ids));
        this.edit([...repaired, { op: 'deleteCols', sheet: sheet.id, columns: ids }], { urgent: true, undoable, group: repaired.length > 0 });
        this.view.select({ row: this.view.active.row, column: this.view.selection.left });
    }

    #repairFormulas(sheet, rows, columns) {
        return this.#rewriteFormulas((formula, own) => shrinkRanges(formula, sheet, rows, columns, own === sheet), (own, rowId, columnId) => own === sheet && (rows.has(rowId) || columns.has(columnId)));
    }

    #rewriteFormulas(change, skip = () => false) {
        const units = [];
        for (const own of this.model.sheets) {
            for (const row of own.rows.values()) {
                for (const [column, cell] of row.cells) {
                    const next = cell.f && !skip(own, row.id, column) ? change(cell.f, own) : cell.f;
                    if (next !== cell.f) {
                        units.push({ key: `${own.id}/${row.id}/${column}`, value: { v: cell.v ?? null, f: next } });
                    }
                }
            }
        }
        return split(this.model.implode(units));
    }

    /** Writes a block of `{ v, f, s }` cells with its top left corner at a position. */
    async #writeBlock(sheet, top, left, grid, { extra = [], group = false } = {}) {
        const cells = [];
        if (grid.length * grid[0].length > MAX_EDIT_CELLS) {
            this.shell.tell(fill(this.text.pasteTooBig, MAX_EDIT_CELLS.toLocaleString(this.format.language)));
            return false;
        }
        if (!this.#ensureColumns(sheet, left + grid[0].length) || !await this.#ensureRows(sheet, range(top, top + grid.length - 1))) {
            return false;
        }
        grid.forEach((line, y) => line.forEach((cell, x) => {
            if (cell) {
                cells.push([sheet.at(top + y).id, sheet.columns[left + x].id, plain(cell)]);
            }
        }));
        const writes = split([{ op: 'cells', sheet: sheet.id, cells }]);
        const whole = !group || this.live.fitsOneSet([...extra, ...writes]);
        const done = this.edit(whole ? [...extra, ...writes] : writes, { group });
        if (done && !whole) {
            // Too much for one change set: the rest, which empties where a move came from, waits until the copy is safe.
            const { lostCount } = this.live;
            if (!await this.live.flush(LARGE_SAVE_WAIT) || this.live.lostCount !== lostCount || !this.edit(extra)) {
                this.shell.tell(this.text.moveIncomplete);
                return false;
            }
        }
        if (done && sheet === this.sheet) {
            this.view.select({ row: top, column: left }, { row: top + grid.length - 1, column: left + grid[0].length - 1 });
        }
        return done;
    }

    /** Makes columns until a sheet has this many. Returns whether it has. */
    #ensureColumns(sheet, count) {
        const missing = count - sheet.columns.length;
        return missing <= 0 || this.edit([{ op: 'insertCols', sheet: sheet.id, after: sheet.columns.at(-1).id, at: sheet.columns.length, columns: Array.from({ length: missing }, () => randomId()) }], { undoable: false });
    }

    /** Makes the columns that formulas are about to refer to. One past the limit stays missing, and reads `#REF!`. */
    #ensureReferred(references) {
        for (const { sheet, column } of references) {
            if (sheet && column < MAX_COLUMNS) {
                this.#ensureColumns(sheet, column + 1);
            }
        }
    }

    // ── Clipboard ──

    async #onCopy(event, cut) {
        if (this.#editing || !this.#inGrid(event)) {
            return;
        }
        event.preventDefault();
        const { sheet } = this;
        const { top, bottom, left, right: end } = this.view.selection;
        const last = Math.min(bottom, Math.max(top, sheet.rowCount - 1));
        const right = Math.min(end, Math.max(left, sheet.columns.length - 1));
        if ((last - top + 1) * (right - left + 1) > MAX_EDIT_CELLS || firstMissing(sheet, top, Math.min(last, sheet.rowCount - 1)) !== null) {
            // The clipboard can only be filled while the event runs, so rows still to be loaded need a second try.
            if ((last - top + 1) * (right - left + 1) > MAX_EDIT_CELLS) {
                this.shell.tell(fill(this.text.pasteTooBig, MAX_EDIT_CELLS.toLocaleString(this.format.language)));
            } else if (await this.#ensureRows(sheet, range(top, Math.min(last, sheet.rowCount - 1)))) {
                this.shell.tell(this.text.copyAgain);
            }
            return;
        }
        const grid = range(top, last).map(row => range(left, right).map(column => {
            const cell = sheet.cell(row, column);
            return { cell, text: this.format.display(cell) };
        }));
        const id = randomId();
        const { text, html } = writeClipboard(grid, id);
        event.clipboardData.setData('text/plain', text);
        event.clipboardData.setData('text/html', html);
        this.#copied = { id, sheet, top, left, rowIds: range(top, last).map(row => sheet.at(row)?.id), columnIds: range(left, right).map(column => sheet.columns[column]?.id), grid: grid.map(line => line.map(({ cell }) => cell ? { v: cell.v ?? null, f: cell.f, e: cell.e, s: cell.s } : null)) };
        this.#cut = cut && !this.readOnly ? id : null;
    }

    async #onPaste(event) {
        if (this.#editing || !this.#inGrid(event) || this.readOnly) {
            return;
        }
        event.preventDefault();
        const file = event.clipboardData.files[0];
        const valuesOnly = this.#pasteValues;
        this.#pasteValues = false;
        if (file && !event.clipboardData.types.some(type => type.startsWith('text/'))) {
            await this.#import(file);
            return;
        }
        await this.#take(event.clipboardData, valuesOnly);
    }

    /** Writes what was copied or dragged here at the selection. */
    async #take(transfer, valuesOnly) {
        const html = transfer.getData('text/html');
        const text = transfer.getData('text/plain');
        const { top, left } = this.view.selection;
        const copied = this.#copied && html.includes(`${MARKER}="${this.#copied.id}"`) ? this.#copied : null;
        if (copied) {
            await (this.#cut === copied.id && !valuesOnly ? this.#moveBlock(copied, this.sheet, top, left) : this.#pasteCopied(copied, top, left, valuesOnly));
            return;
        }
        const grid = (html && !valuesOnly ? readHtml(html) : null) ?? readText(text);
        if (grid.length * grid[0].length > MAX_EDIT_CELLS) {
            this.shell.tell(fill(this.text.pasteTooBig, MAX_EDIT_CELLS.toLocaleString(this.format.language)));
            return;
        }
        const cells = [];
        for (const [y, line] of grid.entries()) {
            cells.push(await Promise.all(line.map((cell, x) => this.#fromPasted(cell, top + y, left + x))));
        }
        await this.#writeBlock(this.sheet, top, left, this.#tile(cells));
    }

    async #fromPasted({ text, v, f, r1c1, s }, row, column) {
        const formula = f ?? (r1c1 ? fromR1C1(r1c1, row, column, columnName) : text.startsWith('=') && v === undefined ? text : null);
        const { s: typed, ...content } = formula ? await this.#toContent(formula, this.sheet) : v === undefined ? this.format.parse(text) : { v, s: this.format.parse(text).s };
        const format = typed || s ? { ...typed, ...s } : undefined;
        return { ...content, ...(format ? { s: format } : {}) };
    }

    async #pasteCopied(copied, top, left, valuesOnly) {
        const { sheet } = this;
        const source = this.#tile(copied.grid);
        const height = copied.grid.length;
        const width = copied.grid[0].length;
        // Rows and columns may have come or gone since the copy, and the references count from where the cells are now.
        const down = (row, y) => row - (copied.sheet.positionOf(copied.rowIds[y % height]) ?? copied.top + y % height);
        const across = (column, x) => column - (copied.sheet.columnIndexes.get(copied.columnIds[x % width]) ?? copied.left + x % width);
        if (!valuesOnly) {
            const needed = source.flatMap((line, y) => line.flatMap(cell => cell?.f ? shiftedReferences(cell.f, down(top + y, y), this.model, copied.sheet) : []));
            for (const target of new Set(needed.map(reference => reference.sheet))) {
                await this.#ensureRows(target, needed.filter(reference => reference.sheet === target).map(reference => reference.row));
            }
        }
        if (!this.#ensureColumns(sheet, left + source[0].length)) {
            return;
        }
        if (!valuesOnly) {
            this.#ensureReferred(source.flatMap(line => line.flatMap((cell, x) => cell?.f ? shiftedColumns(cell.f, across(left + x, x), this.model, copied.sheet) : [])));
        }
        const grid = source.map((line, y) => line.map((cell, x) => {
            if (!cell) {
                return { v: null, s: valuesOnly ? undefined : {} };
            }
            if (valuesOnly) {
                return { v: cell.v };
            }
            const f = cell.f ? shift(cell.f, down(top + y, y), across(left + x, x), this.model, copied.sheet) : undefined;
            return { v: cell.f ? null : cell.v, f, s: cell.s ?? {} };
        }));
        if (!valuesOnly && copied.sheet !== sheet) {
            await this.#qualify(grid, copied.sheet, sheet);
        }
        await this.#writeBlock(sheet, top, left, grid);
    }

    /** Formulas pasted into another sheet refer to the same cells of that sheet, as in other spreadsheets. */
    async #qualify(grid, from, to) {
        const cells = grid.flat().filter(cell => cell.f);
        const shown = cells.map(({ f }) => toShown(f, this.model, from));
        const needed = shown.flatMap(formula => shownReferences(formula, this.model, to)).filter(({ sheet }) => sheet === to);
        this.#ensureReferred(shown.flatMap(formula => shownColumns(formula, this.model, to)));
        await this.#ensureRows(to, [...new Set(needed.map(({ row }) => row))]);
        cells.forEach((cell, i) => {
            cell.f = toStored(shown[i], this.model, to);
        });
    }

    /** Repeats a block over a selection that is a multiple of its size. */
    #tile(grid) {
        const { top, bottom, left, right } = this.view.selection;
        const [height, width] = [bottom - top + 1, right - left + 1];
        const repeats = height % grid.length === 0 && width % grid[0].length === 0 && this.view.kind === 'cells';
        return repeats ? range(0, height - 1).map(y => range(0, width - 1).map(x => grid[y % grid.length][x % grid[0].length])) : grid;
    }

    /** Moves cells, with the formulas that refer to them, all or nothing. */
    async #moveBlock(copied, sheet, top, left) {
        this.#cut = null;
        const { sheet: from, rowIds, columnIds, grid } = copied;
        if (!rowIds.every(id => !id || from.rows.has(id)) || !columnIds.every(id => !id || from.columnIndexes.has(id)) || !await this.#ensureRows(sheet, range(top, top + grid.length - 1)) || !this.#ensureColumns(sheet, left + grid[0].length)) {
            return;
        }
        const moved = new Map();
        rowIds.forEach((rowId, y) => columnIds.forEach((columnId, x) => {
            const [toRow, toColumn] = [sheet.at(top + y)?.id, sheet.columns[left + x]?.id];
            if (rowId && columnId && toRow && toColumn) {
                moved.set(`${from.id}/${rowId}/${columnId}`, { sheet: sheet.id, row: toRow, column: toColumn });
            }
        }));
        const targets = new Set([...moved.values()].map(({ sheet: id, row, column }) => `${id}/${row}/${column}`));
        const formulas = this.#rewriteFormulas((formula, own) => followMoved(formula, moved, own.id), (own, row, column) => moved.has(`${own.id}/${row}/${column}`) || targets.has(`${own.id}/${row}/${column}`));
        const sources = [...moved.keys()].filter(key => !targets.has(key)).flatMap(key => [{ key, value: null }, { key: `${key}#f`, value: null }]);
        const cells = grid.map(line => line.map(cell => ({ v: cell?.f ? null : cell?.v ?? null, f: cell?.f ? followMoved(cell.f, moved, from.id, sheet.id) : undefined, s: cell?.s ?? {} })));
        if (await this.#writeBlock(sheet, top, left, cells, { extra: [...formulas, ...split(this.model.implode(sources))], group: true })) {
            this.#copied = null;
        }
    }

    #inGrid(event) {
        return this.view.layer.contains(event.target) || this.view.layer.contains(document.activeElement);
    }

    // ── Pointer: selecting, resizing, filling and moving ──

    #onPointerDown(event) {
        if (event.button !== 0 || event.target === this.#editing?.input) {
            return;
        }
        const resize = event.target.closest('[data-e-sheet-resize]');
        if (resize && !this.readOnly) {
            this.#drag(event, this.#resizing(resize, event));
            return;
        }
        if (event.target === this.view.handle) {
            this.#drag(event, this.#filling());
            return;
        }
        const { row, column } = this.view.hit(event.clientX, event.clientY);
        if (this.#editing) {
            void this.#commit({ move: null });
        }
        const at = { row: row ?? 0, column: column ?? 0 };
        const kind = row === null && column === null ? 'all' : row === null ? 'columns' : column === null ? 'rows' : 'cells';
        if (kind === 'all') {
            this.#selectAll();
            return;
        }
        if (kind === 'cells' && event.pointerType === 'mouse' && this.#onBorder(event)) {
            this.#drag(event, this.#moving(at));
            return;
        }
        if (event.shiftKey) {
            this.view.select(this.view.active, at, kind);
        } else {
            this.view.select(at, at, kind);
        }
        this.#focusGrid();
        // A finger drags the sheet itself.
        if (event.pointerType !== 'touch') {
            this.#drag(event, { move: to => this.view.select(this.view.active, { row: to.row ?? at.row, column: to.column ?? at.column }, kind) });
        }
        event.preventDefault();
    }

    #selectAll() {
        this.view.select({ row: 0, column: 0 }, { row: Math.max(0, this.sheet.rowCount - 1), column: this.sheet.columns.length - 1 });
    }

    #drag(event, { move, end = () => {} }) {
        event.preventDefault();
        const abort = new AbortController();
        const options = { signal: abort.signal };
        const { container } = this.view;
        let last = event;
        const step = () => {
            const box = container.getBoundingClientRect();
            const by = (value, low, high) => value < low ? value - low : value > high ? value - high : 0;
            const [x, y] = [by(last.clientX, box.left + 40, box.right - 8), by(last.clientY, box.top + 20, box.bottom - 8)];
            if (move.length === 1 && (x || y)) {
                container.scrollBy(x / 2, y / 2);
            }
            move(this.view.hit(Math.min(Math.max(last.clientX, box.left + 60), box.right - 20), Math.min(Math.max(last.clientY, box.top + 30), box.bottom - 20)), last);
        };
        const timer = setInterval(step, 50);
        addEventListener('pointermove', next => {
            last = next;
            step();
        }, options);
        const stop = cancelled => {
            clearInterval(timer);
            abort.abort();
            this.view.preview = null;
            this.view.draw();
            if (!cancelled) {
                end();
            }
        };
        addEventListener('pointerup', () => stop(false), options);
        addEventListener('pointercancel', () => stop(true), options);
        addEventListener('keydown', key => key.key === 'Escape' && stop(true), options);
    }

    #resizing(handle, start) {
        const { sheet, view } = this;
        const isColumn = handle.dataset.eSheetResize === 'column';
        const index = Number(isColumn ? handle.parentElement.dataset.column : handle.parentElement.dataset.row);
        const before = isColumn ? view.width(index) : view.height(index);
        const row = isColumn ? null : sheet.at(index);
        let size = before;
        const show = value => {
            if (isColumn) {
                if (sheet.columns[index]) {
                    sheet.columns[index].width = value;
                }
            } else if (row) {
                row.height = value;
            }
            view.draw();
        };
        const original = isColumn ? sheet.columns[index]?.width ?? null : row?.height ?? null;
        return {
            move: (to, event) => {
                size = Math.round(isColumn ? Math.min(2000, Math.max(24, before + event.clientX - start.clientX)) : Math.min(1000, Math.max(16, before + event.clientY - start.clientY)));
                if (isColumn && size !== before) {
                    this.#ensureColumns(sheet, index + 1);
                }
                show(size);
            },
            end: () => {
                show(original);
                if (size !== before && (isColumn ? sheet.columns[index] : row)) {
                    this.edit([isColumn ? { op: 'colSize', sheet: sheet.id, column: sheet.columns[index].id, size } : { op: 'rowSize', sheet: sheet.id, row: row.id, size }]);
                }
            },
        };
    }

    #onBorder(event) {
        const { top, bottom, left, right } = this.view.selection;
        const [first, last] = [this.view.cellElement(top, left), this.view.cellElement(bottom, right)];
        if (!first || !last || this.readOnly) {
            return false;
        }
        const [a, b] = [first.getBoundingClientRect(), last.getBoundingClientRect()];
        const near = (value, edge) => Math.abs(value - edge) <= 3;
        const within = event.clientX >= a.left - 3 && event.clientX <= b.right + 3 && event.clientY >= a.top - 3 && event.clientY <= b.bottom + 3;
        return within && (near(event.clientX, a.left) || near(event.clientX, b.right) || near(event.clientY, a.top) || near(event.clientY, b.bottom));
    }

    #moving(from) {
        const { view, sheet } = this;
        const source = view.selection;
        let target = null;
        return {
            move: to => {
                const row = Math.max(0, source.top + (to.row ?? from.row) - from.row);
                const column = Math.min(Math.max(0, source.left + (to.column ?? from.column) - from.column), view.columnTotal - 1 - (source.right - source.left));
                target = { row, column };
                view.preview = { top: row, left: column, bottom: row + source.bottom - source.top, right: column + source.right - source.left };
                view.draw();
            },
            end: async () => {
                if (!target || (target.row === source.top && target.column === source.left) || !await this.#selectedRows()) {
                    return;
                }
                const rows = range(source.top, Math.min(source.bottom, sheet.rowCount - 1));
                const columns = range(source.left, source.right);
                if (rows.length > 0) {
                    await this.#moveBlock({ sheet, top: source.top, left: source.left, rowIds: rows.map(row => sheet.at(row).id), columnIds: columns.map(column => sheet.columns[column]?.id), grid: rows.map(row => columns.map(column => sheet.cell(row, column))) }, sheet, target.row, target.column);
                }
            },
        };
    }

    #filling() {
        const { view } = this;
        const source = view.selection;
        let target = source;
        return {
            move: to => {
                const row = to.row ?? 0;
                const column = to.column ?? 0;
                const [down, across] = [Math.max(row - source.bottom, source.top - row, 0), Math.max(column - source.right, source.left - column, 0)];
                target = down >= across
                    ? { ...source, top: Math.min(source.top, row), bottom: Math.max(source.bottom, row) }
                    : { ...source, left: Math.min(source.left, column), right: Math.max(source.right, column) };
                view.preview = target;
                view.draw();
            },
            end: () => void this.#fill(source, target),
        };
    }

    async #fill(source, target) {
        const { sheet } = this;
        const vertical = target.top !== source.top || target.bottom !== source.bottom;
        if (!vertical && target.left === source.left && target.right === source.right) {
            return;
        }
        if (!await this.#ensureRows(sheet, range(source.top, source.bottom))) {
            return;
        }
        const lines = vertical ? range(source.left, source.right) : range(source.top, source.bottom);
        const [start, end] = vertical ? [source.top, source.bottom] : [source.left, source.right];
        const positions = vertical ? range(target.top, target.bottom) : range(target.left, target.right);
        const needed = [];
        const neededColumns = [];
        const filled = lines.map(across => {
            const cells = range(start, end).map(along => vertical ? sheet.cell(along, across) : sheet.cell(across, along));
            const next = series(cells);
            return positions.map(along => {
                if (along >= start && along <= end) {
                    return undefined;
                }
                const offset = along - start;
                const from = ((offset % cells.length) + cells.length) % cells.length;
                const cell = cells[from];
                if (cell?.f) {
                    const by = offset - from;
                    needed.push(...shiftedReferences(cell.f, vertical ? by : 0, this.model, sheet));
                    neededColumns.push(...shiftedColumns(cell.f, vertical ? 0 : by, this.model, sheet));
                    return { formula: cell.f, by, s: cell.s };
                }
                return { v: next(offset, cell), s: cell?.s };
            });
        });
        if (!this.#ensureColumns(sheet, target.right + 1) || !await this.#ensureRows(sheet, range(target.top, target.bottom))) {
            return;
        }
        this.#ensureReferred(neededColumns);
        for (const other of new Set(needed.map(reference => reference.sheet))) {
            await this.#ensureRows(other, needed.filter(reference => reference.sheet === other).map(reference => reference.row));
        }
        const cells = [];
        filled.forEach((line, i) => line.forEach((cell, j) => {
            if (!cell) {
                return;
            }
            const [row, column] = vertical ? [positions[j], lines[i]] : [lines[i], positions[j]];
            const content = cell.formula ? { v: null, f: shift(cell.formula, vertical ? cell.by : 0, vertical ? 0 : cell.by, this.model, sheet) } : { v: cell.v };
            cells.push([sheet.at(row).id, sheet.columns[column].id, plain({ ...content, s: cell.s ?? {} })]);
        }));
        this.edit(split([{ op: 'cells', sheet: sheet.id, cells }]));
        this.view.select({ row: target.top, column: target.left }, { row: target.bottom, column: target.right });
    }

    // ── Keyboard and commands ──

    #onKeyDown(event) {
        if (this.#editing || event.isComposing || event.defaultPrevented) {
            return;
        }
        const { view, sheet } = this;
        const command = event.ctrlKey || event.metaKey;
        const key = event.key;
        if (command && !event.altKey) {
            const shortcuts = { b: 'bold', i: 'italic', u: 'underline', z: event.shiftKey ? 'redo' : 'undo', y: 'redo' };
            if (shortcuts[key.toLowerCase()]) {
                event.preventDefault();
                this.#run(shortcuts[key.toLowerCase()]);
                return;
            }
            if (key.toLowerCase() === 'a') {
                event.preventDefault();
                this.#selectAll();
                return;
            }
            this.#pasteValues = key.toLowerCase() === 'v' && event.shiftKey;
        }
        const page = Math.max(1, view.visible.bottom - view.visible.top - 1);
        const from = event.shiftKey ? view.head : view.active;
        const last = { row: Math.max(0, sheet.rowCount - 1), column: sheet.columns.length - 1 };
        const moves = {
            ArrowUp: () => ({ row: command ? 0 : from.row - 1, column: from.column }),
            ArrowDown: () => ({ row: command ? last.row : from.row + 1, column: from.column }),
            ArrowLeft: () => ({ row: from.row, column: command ? 0 : from.column - 1 }),
            ArrowRight: () => ({ row: from.row, column: command ? last.column : from.column + 1 }),
            PageUp: () => ({ row: from.row - page, column: from.column }),
            PageDown: () => ({ row: from.row + page, column: from.column }),
            Home: () => ({ row: command ? 0 : from.row, column: 0 }),
            End: () => ({ row: command ? last.row : from.row, column: last.column }),
        };
        if (moves[key]) {
            event.preventDefault();
            const to = moves[key]();
            if (event.shiftKey) {
                view.select(view.active, to, view.kind);
            } else {
                view.select(to);
            }
            view.reveal(view.head);
            this.#focusGrid();
            return;
        }
        if (this.readOnly || command) {
            return;
        }
        if (key === 'Enter' || key === 'F2') {
            event.preventDefault();
            this.#openEditor();
        } else if (key === 'Delete' || key === 'Backspace') {
            event.preventDefault();
            void this.#clearCells();
        } else if ((key.length === 1 && !event.altKey) || key === 'Process' || key === 'Dead') {
            // The editor takes the focus before the key does anything, so the character, or the composition it starts, lands in it.
            this.#openEditor({ text: '' });
        }
    }

    #run(command, value) {
        const toggle = name => {
            const { row, column } = this.view.active;
            const on = !this.sheet.cell(row, column)?.s?.[name];
            return this.#changeFormat(format => ({ ...format, [name]: on }));
        };
        const align = name => {
            const { row, column } = this.view.active;
            const same = this.sheet.cell(row, column)?.s?.align === name;
            return this.#changeFormat(format => ({ ...format, align: same ? undefined : name }));
        };
        const decimals = by => this.#changeFormat(format => ({ ...format, decimals: Math.min(10, Math.max(0, (format.decimals ?? (['number', 'currency'].includes(format.number) ? 2 : 0)) + by)) }));
        const { row, column } = this.view.active;
        const commands = {
            undo: () => this.#revert(() => this.live.undo()),
            redo: () => this.#revert(() => this.live.redo()),
            bold: () => toggle('bold'),
            italic: () => toggle('italic'),
            underline: () => toggle('underline'),
            left: () => align('left'),
            center: () => align('center'),
            right: () => align('right'),
            color: () => this.#changeFormat(format => ({ ...format, color: value })),
            fill: () => this.#changeFormat(format => ({ ...format, fill: value })),
            number: () => this.#changeFormat(format => ({ ...format, number: value || undefined })),
            moreDecimals: () => decimals(1),
            fewerDecimals: () => decimals(-1),
            clearFormat: () => this.#changeFormat(() => ({})),
            insertRowAbove: () => this.#insertRows(false),
            insertRowBelow: () => this.#insertRows(true),
            insertColumnLeft: () => this.#insertColumns(false),
            insertColumnRight: () => this.#insertColumns(true),
            deleteRows: () => this.#deleteRows(),
            deleteColumns: () => this.#deleteColumns(),
            freeze: () => this.edit([{ op: 'freeze', sheet: this.sheet.id, rows: Math.min(20, row), columns: Math.min(20, column, this.sheet.columns.length) }]),
            unfreeze: () => this.edit([{ op: 'freeze', sheet: this.sheet.id, rows: 0, columns: 0 }]),
            open: () => chooseFile('.csv,.tsv,.txt,.json,text/csv', file => this.#import(file)),
            exportCsv: () => this.#exportCsv(),
            exportNative: () => this.#exportNative(false),
            addSheet: () => this.#addSheet(),
            renameSheet: () => this.#renameSheet(this.sheet),
            deleteSheet: () => this.#deleteSheet(this.sheet),
        };
        if (this.#editing) {
            void this.#commit({ move: null }).then(() => commands[command]());
            return;
        }
        void commands[command]();
    }

    #openMenu(anchorElement, name) {
        const groups = name === 'table'
            ? [['insertRowAbove', 'insertRowBelow', 'insertColumnLeft', 'insertColumnRight'], ['deleteRows', 'deleteColumns'], ['freeze', 'unfreeze']]
            : [['open'], ['exportCsv', 'exportNative'], ['addSheet', 'renameSheet', 'deleteSheet']];
        this.menu?.remove();
        this.menu = openMenu(slot(this.root, 'app'), anchorElement, groups.map(group => group.map(command => [this.text[command], () => {
            this.#focusGrid();
            this.#run(command);
        }])), this.classes);
    }

    // ── Sheets ──

    #addSheet() {
        const id = randomId();
        const op = { op: 'insertSheet', sheet: id, name: this.model.uniqueName(`${this.text.sheet} ${this.model.sheets.length + 1}`), after: this.sheet.id, columns: Array.from({ length: 26 }, () => randomId()) };
        if (this.edit([op], { urgent: true })) {
            this.#open(this.model.sheet(id));
        }
    }

    #renameSheet(sheet) {
        const tab = slot(this.root, 'tabs').querySelector(`[data-e-sheet="${sheet.id}"]`);
        if (this.readOnly || !tab || !this.live.isEditable) {
            return;
        }
        const input = document.createElement('input');
        input.className = tab.className;
        input.value = sheet.name;
        input.maxLength = 100;
        input.setAttribute('aria-label', this.text.sheetName);
        tab.replaceWith(input);
        input.select();
        let finished = false;
        const finish = keep => {
            if (finished) {
                return;
            }
            finished = true;
            const name = input.value.trim();
            input.remove();
            slot(this.root, 'tabs').eDrawn = null;
            if (keep && name && name !== sheet.name) {
                this.edit([{ op: 'renameSheet', sheet: sheet.id, name: this.model.uniqueName(name, sheet) }]);
            }
            this.#drawTabs();
        };
        input.addEventListener('blur', () => finish(true));
        input.addEventListener('keydown', event => {
            event.stopPropagation();
            if (event.key === 'Enter' || event.key === 'Escape') {
                event.preventDefault();
                finish(event.key === 'Enter');
            }
        });
        input.focus();
    }

    async #deleteSheet(sheet) {
        if (this.model.sheets.length > 1 && await confirmAction({ title: this.text.deleteSheet, message: fill(this.text.deleteSheetMessage, sheet.name), danger: true })) {
            this.edit([{ op: 'deleteSheet', sheet: sheet.id }], { undoable: false, urgent: true });
        }
    }

    // ── Files ──

    async #import(file) {
        if (this.#importing || this.readOnly || !this.live.isEditable) {
            return;
        }
        const extension = file.name.split('.').pop().toLowerCase();
        if (/^(xl\w+|ods|numbers)$/.test(extension)) {
            this.shell.tell(this.text.useCsv);
            return;
        }
        if (file.size > MAX_FILE) {
            this.shell.tell(fill(this.text.fileTooBig, file.name));
            return;
        }
        this.#importing = true;
        const worker = new Worker(new URL('./spreadsheet/files-worker.js', import.meta.url), { type: 'module' });
        const name = file.name.replace(/\.[^.]+$/, '').replace(/[\u0000-\u001f]/g, '').trim().slice(0, 80) || this.text.sheet;
        // Sheets get new ids here. A formula can name one that comes later in the file, so ids are given out on first use.
        const ids = new Map();
        const idOf = source => ids.get(source) ?? ids.set(source, randomId()).get(source);
        let current = null;
        let count = 0;
        const outcome = await new Promise(resolve => {
            worker.onerror = () => resolve('error');
            worker.onmessage = async ({ data }) => {
                if (data.type === 'sheet') {
                    const id = idOf(data.source);
                    const columns = data.columns.map(column => column.id ?? randomId());
                    const op = { op: 'insertSheet', sheet: id, name: this.model.uniqueName(data.name?.trim() || name), columns };
                    const sizes = data.columns.filter(column => column.width >= 16 && column.width <= 2000).map(column => ({ op: 'colSize', sheet: id, column: column.id, size: column.width }));
                    const freeze = data.frozenRows || data.frozenColumns ? [{ op: 'freeze', sheet: id, rows: Math.min(20, data.frozenRows), columns: Math.min(20, data.frozenColumns) }] : [];
                    if (!this.edit([op, ...sizes, ...freeze], { undoable: false })) {
                        resolve('stopped');
                        return;
                    }
                    current = { id, columns, last: null };
                    this.#open(this.model.sheet(id));
                } else if (data.type === 'rows') {
                    if (!this.#importRows(current, data.rows, idOf)) {
                        resolve('stopped');
                        return;
                    }
                    count += data.rows.length;
                    this.shell.tell(fill(this.text.importing, count.toLocaleString(this.format.language)));
                    // Reading further ahead of what is saved would only make an interruption cost more.
                    if (!this.preview && count % 5000 === 0 && !await this.live.flush(60000)) {
                        resolve('stopped');
                        return;
                    }
                } else if (data.type === 'dropped') {
                    this.dropped = true;
                    return;
                } else {
                    resolve(data.type);
                    return;
                }
                worker.postMessage({ type: 'next' });
            };
            worker.postMessage({ type: 'read', kind: extension === 'json' ? 'native' : 'csv', file, language: this.format.language, currency: this.format.currency });
        });
        worker.terminate();
        this.#importing = false;
        if (outcome === 'end') {
            this.dropped ? this.shell.tell(this.text.importDropped) : this.shell.dismiss();
        } else {
            this.shell.tell(outcome === 'error' && count === 0 ? fill(this.text.fileNotRead, file.name) : fill(this.text.importStopped, count.toLocaleString(this.format.language)));
        }
        this.dropped = false;
    }

    #importRows(target, rows, idOf) {
        const ids = rows.map(row => row.id ?? randomId());
        const cells = [];
        const sizes = [];
        rows.forEach((row, y) => {
            row.cells.forEach((wire, x) => {
                if (wire !== null && wire !== undefined && wire !== '') {
                    const cell = wire.f ? { ...wire, f: wire.f.replace(/\{([\w-]+)!/g, (match, id) => `{${idOf(id)}!`) } : wire;
                    cells.push([ids[y], target.columns[x], cell]);
                }
            });
            if (row.height >= 8 && row.height <= 1000) {
                sizes.push({ op: 'rowSize', sheet: target.id, row: ids[y], size: row.height });
            }
        });
        const insert = { op: 'insertRows', sheet: target.id, ...(target.last ? { after: target.last } : {}), rows: ids };
        target.last = ids.at(-1);
        return this.edit([insert, ...split(cells.length > 0 ? [{ op: 'cells', sheet: target.id, cells }] : []), ...sizes], { undoable: false });
    }

    /** Every row of a sheet in order, reading the ones that aren't loaded. */
    async* #allRows(sheet, offline) {
        for (let position = 0; position < sheet.rowCount;) {
            const row = sheet.at(position);
            if (row) {
                yield row;
                position++;
                continue;
            }
            const data = offline || this.preview ? null : await this.live.request('range', { 'e.sheet': sheet.id, 'e.top': position, 'e.count': Math.min(EXPORT_ROWS, this.#rowsPerRead(sheet)) });
            if (!data?.rows?.length) {
                if (offline || this.preview) {
                    position++;
                    continue;
                }
                throw new Error('Rows missing.');
            }
            // Not kept: an export can be far larger than the cache.
            for (const { id, height, cells } of data.rows) {
                yield { id, height, cells: new Map(Object.entries(cells).map(([column, cell]) => [column, cell !== null && typeof cell === 'object' ? cell : { v: cell }])) };
            }
            position += data.rows.length;
        }
    }

    async #export(write) {
        try {
            if (!this.live.isSaved && !this.preview) {
                await this.live.flush();
            }
            await write();
            this.shell.dismiss();
        } catch {
            this.shell.tell(this.text.loadFailed);
        }
    }

    #exportCsv() {
        const { sheet } = this;
        return this.#export(async () => {
            const parts = ['﻿'];
            let count = 0;
            for await (const row of this.#allRows(sheet, false)) {
                parts.push(`${sheet.columns.map(({ id }) => csvField(this.format.display(row.cells.get(id)), typeof row.cells.get(id)?.v === 'number')).join(',').replace(/,+$/, '')}\r\n`);
                if (++count % 10000 === 0) {
                    this.shell.tell(fill(this.text.exporting, count.toLocaleString(this.format.language)));
                }
            }
            download(`${sheet.name}.csv`, parts, 'text/csv;charset=utf-8');
        });
    }

    /** The whole workbook in the format that `Workbook.Load` and the import read. `offline` takes only what is here. */
    #exportNative(offline) {
        const write = async () => {
            const parts = ['{"format":"emblazor-workbook","version":1,"sheets":['];
            for (const [i, sheet] of this.model.sheets.entries()) {
                const { id, name, columns, frozenRows, frozenColumns } = sheet;
                const header = JSON.stringify({ id, name, columns: columns.map(column => column.width ? column : { id: column.id }), frozenRows, frozenColumns });
                parts.push(`${i > 0 ? ',' : ''}${header.slice(0, -1)},"rows":[`);
                let first = true;
                for await (const row of this.#allRows(sheet, offline)) {
                    const cells = Object.fromEntries([...row.cells].map(([column, cell]) => [column, plain({ v: cell.v ?? null, f: cell.f, e: cell.e, s: cell.s })]));
                    parts.push(`${first ? '' : ','}${JSON.stringify({ id: row.id, ...(row.height ? { height: row.height } : {}), cells })}`);
                    first = false;
                }
                parts.push(']}');
            }
            parts.push(']}');
            download(`${this.root.dataset.eDocument}.json`, parts, 'application/json');
        };
        return offline ? write() : this.#export(write);
    }

    #listen() {
        const { signal } = this.#abort;
        const { layer, container } = this.view;
        const on = (target, type, handler) => target.addEventListener(type, handler, { signal });
        on(layer, 'pointerdown', event => this.#onPointerDown(event));
        on(layer, 'dblclick', event => event.target.closest('[data-e-sheet-cell]') && this.#openEditor());
        on(layer, 'keydown', event => this.#onKeyDown(event));
        on(layer, 'contextmenu', event => {
            const cell = event.target.closest('[data-e-sheet-cell], [data-e-sheet-head]');
            if (!cell || this.readOnly || this.#editing) {
                return;
            }
            event.preventDefault();
            const { row, column } = this.view.hit(event.clientX, event.clientY);
            const { top, bottom, left, right } = this.view.selection;
            const at = { row: row ?? 0, column: column ?? 0 };
            if (at.row < top || at.row > bottom || at.column < left || at.column > right) {
                this.view.select(at, at, row === null ? 'columns' : column === null ? 'rows' : 'cells');
            }
            this.#openMenu({ getBoundingClientRect: () => new DOMRect(event.clientX, event.clientY, 0, 0) }, 'table');
        });
        onClipboard(this.root, 'copy', event => this.#onCopy(event, false), signal);
        onClipboard(this.root, 'cut', event => this.#onCopy(event, true), signal);
        onClipboard(this.root, 'paste', event => this.#onPaste(event), signal);
        on(container, 'dragover', event => event.dataTransfer.types.some(type => type === 'Files' || type.startsWith('text/')) && event.preventDefault());
        on(container, 'drop', event => {
            event.preventDefault();
            if (event.dataTransfer.files.length > 0) {
                void this.#import(event.dataTransfer.files[0]);
                return;
            }
            const { row, column } = this.view.hit(event.clientX, event.clientY);
            if (row !== null && column !== null && !this.#editing && !this.readOnly && this.live.isEditable) {
                this.view.select({ row, column });
                this.#focusGrid();
                void this.#take(event.dataTransfer, false);
            }
        });
        on(this.bar, 'focus', () => this.#openEditor({ inBar: true }));
        on(this.bar, 'input', () => this.#onEditorInput(this.bar.value));
        on(this.bar, 'keydown', event => this.#editing && this.#onEditorKey(event));
        on(this.bar, 'blur', () => this.#onEditorBlur());
        on(this.root, 'click', event => {
            const command = event.target.closest('button[data-e-command]');
            const menu = event.target.closest('[data-e-menu-button]');
            if (command) {
                this.#run(command.dataset.eCommand);
            } else if (menu) {
                this.#openMenu(menu, menu.dataset.eMenuButton);
            }
        });
        // Buttons leave the focus, and so the selection, where it is.
        on(this.root, 'mousedown', event => event.target.closest('button[data-e-command]') && event.preventDefault());
        const toolbar = slot(this.root, 'toolbar');
        if (toolbar) {
            toolbarKeys(toolbar, signal);
        }
        on(this.root, 'change', event => event.target.matches('select[data-e-command], input[data-e-command]') && this.#run(event.target.dataset.eCommand, event.target.value));
        on(slot(this.root, 'tabs'), 'keydown', event => {
            const tabs = [...event.currentTarget.querySelectorAll('[role="tab"]')];
            const step = { ArrowLeft: -1, ArrowRight: 1 }[event.key];
            const at = tabs.indexOf(document.activeElement);
            if (step && at >= 0) {
                event.preventDefault();
                tabs[(at + step + tabs.length) % tabs.length].click();
                slot(this.root, 'tabs').querySelector('[aria-selected="true"]').focus();
            } else if (event.key === 'F2' && at >= 0) {
                event.preventDefault();
                this.#renameSheet(this.sheet);
            }
        });
    }
}

function cellOperation(op, target) {
    const [sheet, row, column] = target.split('/');
    return { op, sheet, row, column };
}

/** A cell as it travels: a bare value when that's all there is. */
function plain({ v = null, f, e, s }) {
    return f || e || s ? { ...(v === null ? {} : { v }), ...(f ? { f } : {}), ...(e ? { e } : {}), ...(s ? { s } : {}) } : v;
}

/** Keeps every operation well under a change set's size, so that a large edit can be divided between several. */
function split(operations) {
    return operations.flatMap(op => op.cells?.length > CELLS_PER_OPERATION ? chunk(op.cells, CELLS_PER_OPERATION).map(cells => ({ ...op, cells })) : [op]);
}

function range(from, to) {
    return Array.from({ length: Math.max(0, to - from + 1) }, (_, i) => from + i);
}

function firstMissing(sheet, from, to) {
    for (let position = from; position <= to; position++) {
        if (!sheet.at(position)) {
            return position;
        }
    }
    return null;
}

/** How a fill continues: numbers and dates by their step, text ending in a number by one, anything else repeats. */
function series(cells) {
    const values = cells.map(cell => cell?.v ?? null);
    const isDate = cells.every(cell => cell?.s?.number === 'date');
    if (values.every(value => typeof value === 'number') && (values.length > 1 || isDate)) {
        const step = values.length > 1 ? (values.at(-1) - values[0]) / (values.length - 1) : 1;
        return offset => Number((values[0] + step * offset).toPrecision(15));
    }
    const numbered = values.map(value => typeof value === 'string' ? /^(.*?)(\d+)$/.exec(value) : null);
    if (numbered.every(match => match && match[1] === numbered[0][1])) {
        const first = Number(numbered[0][2]);
        const step = numbered.length > 1 ? Number(numbered[1][2]) - first : 1;
        return offset => `${numbered[0][1]}${Math.max(0, first + step * offset)}`;
    }
    return (offset, cell) => cell?.v ?? null;
}
