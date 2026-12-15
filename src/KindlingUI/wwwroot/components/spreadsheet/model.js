import { chunk } from '../../core/chunk.js';

const MAX_CACHED_ROWS = 100000;

export const SIZE = '#size';

/** A cell as it travels: a plain value, or `{ v, f, e, s }` when there's more to it. */
export function fromWire(wire) {
    return wire !== null && typeof wire === 'object' ? wire : { v: wire };
}

export function contentOf(cell) {
    if (!cell || ((cell.v ?? null) === null && !cell.f && !cell.e)) {
        return null;
    }
    const content = { v: cell.v ?? null };
    if (cell.f) {
        content.f = cell.f;
    }
    if (cell.e) {
        content.e = cell.e;
    }
    return content;
}

function toWire(content) {
    if (!content || (!content.f && !content.e)) {
        return content?.v ?? null;
    }
    return Object.fromEntries(Object.entries(content).filter(([, value]) => value !== null && value !== undefined));
}

/**
 * The part of a workbook the browser holds: every sheet's columns, and the rows it has seen. Rows and columns are known
 * by id; positions move as rows come and go above them. The formula worker keeps one of these too.
 */
export class WorkbookModel {
    constructor(sheets) {
        this.sheets = sheets.map(info => new Sheet(info));
    }

    sheet(id) {
        return this.sheets.find(sheet => sheet.id === id) ?? null;
    }

    sheetNamed(name) {
        return this.sheets.find(sheet => sheet.name.toLowerCase() === name.toLowerCase()) ?? null;
    }

    /** Takes over the server's list of sheets, keeping the rows of those that remain. */
    adopt(infos) {
        this.sheets = infos.map(info => {
            const sheet = this.sheet(info.id) ?? new Sheet(info);
            sheet.describe(info);
            return sheet;
        });
    }

    uniqueName(name, except = null) {
        const taken = new Set(this.sheets.filter(sheet => sheet !== except).map(sheet => sheet.name.toLowerCase()));
        let candidate = name;
        for (let i = 2; taken.has(candidate.toLowerCase()); i++) {
            candidate = `${name} (${i})`;
        }
        return candidate;
    }

    // Unit keys: sheet/row/column for content, with #f for format, sheet/row/#size and sheet/column#size for sizes,
    // sheet/#freeze and sheet/#name.

    read(key) {
        const [sheetId, first, second] = key.split('/');
        const sheet = this.sheet(sheetId);
        if (!sheet) {
            return null;
        }
        if (first === '#name') {
            return sheet.name;
        }
        if (first === '#freeze') {
            return { rows: sheet.frozenRows, columns: sheet.frozenColumns };
        }
        if (second === undefined) {
            return sheet.column(first.slice(0, -SIZE.length))?.width ?? null;
        }
        const row = sheet.rows.get(first);
        if (second === SIZE) {
            return row?.height ?? null;
        }
        return second.endsWith('#f') ? row?.cells.get(second.slice(0, -2))?.s ?? null : contentOf(row?.cells.get(second));
    }

    write(key, value) {
        const [sheetId, first, second] = key.split('/');
        const sheet = this.sheet(sheetId);
        if (!sheet) {
            return;
        }
        if (first === '#name') {
            sheet.name = value;
        } else if (first === '#freeze') {
            sheet.frozenRows = value.rows;
            sheet.frozenColumns = value.columns;
        } else if (second === undefined) {
            sheet.resizeColumn(first.slice(0, -SIZE.length), value);
        } else {
            const row = sheet.rows.get(first);
            if (!row) {
                return;
            }
            if (second === SIZE) {
                row.height = value;
            } else if (second.endsWith('#f')) {
                setCell(row, second.slice(0, -2), { s: value && Object.keys(value).length > 0 ? value : null });
            } else {
                setCell(row, second, { v: value?.v ?? null, f: value?.f ?? null, e: value?.e ?? null, fresh: false });
            }
        }
    }

    explode(op) {
        const at = `${op.sheet}/`;
        switch (op.op) {
            case 'cells':
                return op.cells.flatMap(([row, column, wire], item) => {
                    const cell = fromWire(wire);
                    const units = [{ key: `${at}${row}/${column}`, value: contentOf(cell), item }];
                    if (cell.s) {
                        units.push({ key: `${at}${row}/${column}#f`, value: cell.s, item });
                    }
                    return units;
                });
            case 'format':
                return op.cells.map(([row, column], item) => ({ key: `${at}${row}/${column}#f`, value: op.format ?? null, item }));
            case 'rowSize':
                return [{ key: `${at}${op.row}/${SIZE}`, value: op.size ?? null, item: 0 }];
            case 'colSize':
                return [{ key: `${at}${op.column}${SIZE}`, value: op.size ?? null, item: 0 }];
            case 'freeze':
                return [{ key: `${at}#freeze`, value: { rows: op.rows, columns: op.columns }, item: 0 }];
            case 'renameSheet':
                return [{ key: `${at}#name`, value: op.name, item: 0 }];
            default:
                return null;
        }
    }

    implode(units) {
        const cells = new Map();
        const formats = new Map();
        const others = [];
        for (const { key, value } of units) {
            const [sheet, first, second] = key.split('/');
            if (first === '#name') {
                others.push({ op: 'renameSheet', sheet, name: value });
            } else if (first === '#freeze') {
                others.push({ op: 'freeze', sheet, ...value });
            } else if (second === undefined) {
                others.push({ op: 'colSize', sheet, column: first.slice(0, -SIZE.length), size: value });
            } else if (second === SIZE) {
                others.push({ op: 'rowSize', sheet, row: first, size: value });
            } else if (second.endsWith('#f')) {
                const group = `${sheet} ${JSON.stringify(value)}`;
                if (!formats.has(group)) {
                    formats.set(group, { op: 'format', sheet, cells: [], ...(value ? { format: value } : {}) });
                }
                formats.get(group).cells.push([first, second.slice(0, -2)]);
            } else {
                if (!cells.has(sheet)) {
                    cells.set(sheet, { op: 'cells', sheet, cells: [] });
                }
                cells.get(sheet).cells.push([first, second, toWire(value)]);
            }
        }
        return [...others, ...cells.values(), ...formats.values()];
    }

    apply(op, canWrite = () => true) {
        const sheet = this.sheet(op.sheet);
        if (op.op === 'insertSheet') {
            if (!sheet) {
                const after = this.sheets.findIndex(s => s.id === op.after);
                this.sheets.splice(after < 0 ? this.sheets.length : after + 1, 0, new Sheet({ id: op.sheet, name: op.name, rowCount: 0, columns: op.columns.map(id => ({ id })) }));
            }
            return;
        }
        if (!sheet) {
            return;
        }
        switch (op.op) {
            case 'insertRows': sheet.insertRows(op); break;
            case 'deleteRows': sheet.deleteRows(op); break;
            case 'insertCols': sheet.insertColumns(op); break;
            case 'deleteCols': sheet.deleteColumns(op.columns); break;
            case 'deleteSheet': this.sheets.splice(this.sheets.indexOf(sheet), 1); break;
            case 'results':
                for (const [rowId, column, { f, v = null, e = null }] of op.cells) {
                    const row = sheet.rows.get(rowId);
                    if (row?.cells.get(column)?.f === f && canWrite(`${op.sheet}/${rowId}/${column}`)) {
                        setCell(row, column, { v, e });
                    }
                }
                break;
        }
    }

    /** The operations that undo a structural one, from what is loaded. Read before it's applied. */
    invert(op) {
        const sheet = this.sheet(op.sheet);
        const at = { sheet: op.sheet };
        switch (op.op) {
            case 'insertSheet': return [{ op: 'deleteSheet', ...at }];
            case 'insertRows': return [{ op: 'deleteRows', ...at, rows: op.rows }];
            case 'insertCols': return [{ op: 'deleteCols', ...at, columns: op.columns }];
            case 'deleteRows': return sheet ? sheet.restoreRows(op.rows) : [];
            case 'deleteCols': return sheet ? sheet.restoreColumns(op.columns) : [];
            default: return [];
        }
    }

    removes(op) {
        const ids = new Set(op.op === 'deleteRows' ? op.rows : op.columns);
        switch (op.op) {
            case 'deleteSheet': return key => key.startsWith(`${op.sheet}/`);
            case 'deleteRows': return key => key.startsWith(`${op.sheet}/`) && ids.has(key.split('/')[1]);
            case 'deleteCols': return key => key.startsWith(`${op.sheet}/`) && ids.has(key.split('/')[2]?.replace(/#f$/, ''));
            default: return null;
        }
    }

    /** Folds an edit into the last waiting operation when that says nothing about order. */
    static merge(operations, op) {
        const last = operations.at(-1);
        if (!last || last.op !== op.op || last.sheet !== op.sheet || last.group !== undefined) {
            return false;
        }
        if (op.op === 'cells' || op.op === 'results') {
            const cells = new Map(last.cells.map(cell => [`${cell[0]}/${cell[1]}`, cell]));
            for (const cell of op.cells) {
                const key = `${cell[0]}/${cell[1]}`;
                const format = fromWire(cells.get(key)?.[2] ?? null).s;
                cells.set(key, format && !fromWire(cell[2]).s ? [cell[0], cell[1], { ...fromWire(cell[2]), s: format }] : cell);
            }
            operations[operations.length - 1] = { ...last, cells: [...cells.values()] };
            return true;
        }
        if ((op.op === 'colSize' && last.column === op.column) || (op.op === 'rowSize' && last.row === op.row) || op.op === 'freeze' || op.op === 'renameSheet') {
            operations[operations.length - 1] = op;
            return true;
        }
        return false;
    }
}

function setCell(row, column, changes) {
    const cell = { ...row.cells.get(column), ...changes };
    if ((cell.v ?? null) === null && !cell.f && !cell.e && !cell.s) {
        row.cells.delete(column);
    } else {
        row.cells.set(column, cell);
    }
}

class Sheet {
    constructor(info) {
        this.id = info.id;
        this.rows = new Map();
        this.byPosition = new Map();
        this.known = new Map();
        this.describe(info);
    }

    describe(info) {
        this.name = info.name;
        this.rowCount = info.rowCount ?? 0;
        this.columns = info.columns.map(column => ({ id: column.id, width: column.width ?? null }));
        this.frozenRows = info.frozenRows ?? 0;
        this.frozenColumns = info.frozenColumns ?? 0;
        this.#indexColumns();
    }

    #indexColumns() {
        this.columnIndexes = new Map(this.columns.map((column, i) => [column.id, i]));
    }

    column(id) {
        return this.columns[this.columnIndexes.get(id)] ?? null;
    }

    at(position) {
        return this.byPosition.get(position) ?? null;
    }

    cell(position, columnIndex) {
        return this.at(position)?.cells.get(this.columns[columnIndex]?.id) ?? null;
    }

    /** Where a row is, if that is known, whether or not its cells are loaded. */
    positionOf(rowId) {
        return this.rows.get(rowId)?.position ?? this.known.get(rowId) ?? null;
    }

    remember(positions) {
        for (const [id, position] of Object.entries(positions)) {
            this.known.set(id, position);
        }
    }

    /** Adds rows as the server has them. `settle(key, value)` says what to keep of a cell with unsaved changes. */
    place(top, rows, settle = (key, value) => value) {
        rows.forEach(({ id, height, cells }, i) => {
            const row = { id, position: top + i, height: settle(`${this.id}/${id}/${SIZE}`, height ?? null), cells: new Map(), seen: true };
            const before = this.rows.get(id);
            for (const column of new Set([...Object.keys(cells), ...(before ? before.cells.keys() : [])])) {
                const server = column in cells ? fromWire(cells[column]) : null;
                const key = `${this.id}/${id}/${column}`;
                const content = settle(key, contentOf(server));
                const format = settle(`${key}#f`, server?.s ?? null);
                const old = before?.cells.get(column);
                const same = old?.fresh && content?.f && old.f === content.f;
                setCell(row, column, { ...(same ? { v: old.v, e: old.e, f: old.f, fresh: true } : content), s: format });
            }
            if (before) {
                this.byPosition.delete(before.position);
                this.rows.delete(id);
            }
            const other = this.byPosition.get(row.position);
            if (other) {
                this.rows.delete(other.id);
            }
            this.rows.set(id, row);
            this.byPosition.set(row.position, row);
            this.known.delete(id);
        });
    }

    /** Drops the rows nobody has looked at for longest. */
    trim(mayDrop = () => true, limit = MAX_CACHED_ROWS) {
        for (const row of this.rows.values()) {
            if (this.rows.size <= limit) {
                return;
            }
            if (mayDrop(row)) {
                this.rows.delete(row.id);
                this.byPosition.delete(row.position);
                this.known.set(row.id, row.position);
            }
        }
    }

    touch(row) {
        this.rows.delete(row.id);
        this.rows.set(row.id, row);
    }

    clear(mayDrop = () => true) {
        for (const row of [...this.rows.values()]) {
            if (mayDrop(row)) {
                this.rows.delete(row.id);
            }
        }
        this.byPosition = new Map([...this.rows.values()].map(row => [row.position, row]));
        this.known.clear();
    }

    resizeColumn(id, width) {
        const column = this.column(id);
        if (column) {
            column.width = width;
        }
    }

    insertRows({ after, at, rows }) {
        const added = rows.filter(id => !this.rows.has(id));
        const anchor = after ? this.positionOf(after) : -1;
        const position = anchor === null ? Math.min(at ?? this.rowCount, this.rowCount) : anchor + 1;
        this.#move(old => old >= position ? old + added.length : old);
        added.forEach((id, i) => {
            const row = { id, position: position + i, height: null, cells: new Map(), seen: true };
            this.rows.set(id, row);
            this.byPosition.set(row.position, row);
        });
        this.rowCount += added.length;
    }

    deleteRows({ rows, at }) {
        const positions = rows.map((id, i) => this.positionOf(id) ?? at?.[i] ?? null).filter(position => position !== null).sort((a, b) => a - b);
        for (const id of rows) {
            this.rows.delete(id);
            this.known.delete(id);
        }
        this.#move(old => old - countBelow(positions, old));
        this.rowCount = Math.max(0, this.rowCount - rows.length);
    }

    #move(next) {
        this.byPosition = new Map();
        for (const row of this.rows.values()) {
            row.position = next(row.position);
            this.byPosition.set(row.position, row);
        }
        for (const [id, position] of this.known) {
            this.known.set(id, next(position));
        }
    }

    insertColumns({ after, at, columns }) {
        const added = columns.filter(id => !this.columnIndexes.has(id));
        const anchor = after ? this.columnIndexes.get(after) ?? null : -1;
        this.columns.splice(anchor === null ? Math.min(at ?? this.columns.length, this.columns.length) : anchor + 1, 0, ...added.map(id => ({ id, width: null })));
        this.#indexColumns();
    }

    deleteColumns(ids) {
        this.columns = this.columns.filter(column => !ids.includes(column.id));
        this.#indexColumns();
        for (const row of this.rows.values()) {
            ids.forEach(id => row.cells.delete(id));
        }
    }

    restoreRows(ids) {
        const rows = ids.map(id => this.rows.get(id)).filter(Boolean).sort((a, b) => a.position - b.position);
        const operations = [];
        let run = null;
        for (const row of rows) {
            if (run && row.position === run.end + 1) {
                run.op.rows.push(row.id);
                run.end = row.position;
                continue;
            }
            run = { op: { op: 'insertRows', sheet: this.id, at: row.position, rows: [row.id] }, end: row.position };
            const above = this.at(row.position - 1);
            if (above) {
                run.op.after = above.id;
            }
            operations.push(run.op);
        }
        return [...operations, ...this.#contentOf(rows, this.columns.map(column => column.id)), ...rows.filter(row => row.height).map(row => ({ op: 'rowSize', sheet: this.id, row: row.id, size: row.height }))];
    }

    restoreColumns(ids) {
        const operations = [];
        for (const column of this.columns.filter(c => ids.includes(c.id))) {
            const index = this.columnIndexes.get(column.id);
            operations.push({ op: 'insertCols', sheet: this.id, at: index, columns: [column.id], ...(index > 0 ? { after: this.columns[index - 1].id } : {}) });
            if (column.width) {
                operations.push({ op: 'colSize', sheet: this.id, column: column.id, size: column.width });
            }
        }
        return [...operations, ...this.#contentOf([...this.rows.values()], ids)];
    }

    #contentOf(rows, columns) {
        const cells = [];
        for (const row of rows) {
            for (const column of columns) {
                const cell = row.cells.get(column);
                if (cell) {
                    cells.push([row.id, column, cell.s ? { ...contentOf(cell), s: cell.s } : toWire(contentOf(cell))]);
                }
            }
        }
        return chunk(cells, 2000).map(part => ({ op: 'cells', sheet: this.id, cells: part }));
    }
}

function countBelow(sorted, position) {
    let low = 0;
    let high = sorted.length;
    while (low < high) {
        const middle = (low + high) >> 1;
        if (sorted[middle] < position) {
            low = middle + 1;
        } else {
            high = middle;
        }
    }
    return low;
}
