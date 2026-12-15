import { ERRORS, evaluate, FormulaError, isVolatile, parse, references } from './formula.js';
import { WorkbookModel } from './model.js';
import { RangeIndex } from './range-index.js';

const MAX_FORMULA_CELLS = 100000;
const READ_AHEAD = 200;

class Missing {}

/**
 * Keeps the formulas of the rows that have been viewed calculated, recalculating only what a change affects. Rows that
 * were loaded just because a formula refers to them keep their stored results, or one long chain of running totals
 * would pull in the whole sheet.
 *
 * `need(sheetId, from, to)` asks for rows by position, `locate(sheetId, rowId)` for a row whose position isn't known, and
 * `total({ key, token, sheet, top, bottom, columns })` for totals of a range too large to load. They are answered later
 * through `place`, `setLocated` and `setTotal`.
 */
export class Engine {
    #token = 0;

    constructor(sheets, { need, total, locate }) {
        this.need = need;
        this.locate = locate;
        this.askTotal = total;
        this.reset(sheets);
    }

    /** Starts over from a list of sheets, with no rows. */
    reset(sheets) {
        this.model = new WorkbookModel(sheets);
        this.formulas = new Map();
        this.dependents = new Map();
        this.ranges = new Map();
        // Positions change with rows and columns, so an index is thrown away then and made again when it's next needed.
        this.indexes = new Map();
        this.totals = new Map();
        this.waiting = new Set();
        this.dirty = new Set();
        this.asked = new Set();
        this.unlocated = new Set();
    }

    /** Takes rows as the model has them: `[id, { column: { v, f, e } }]`, starting at a position. */
    place(sheetId, top, rows, viewed, rowCount = null) {
        const sheet = this.model.sheet(sheetId);
        if (!sheet) {
            return;
        }
        sheet.rowCount = rowCount ?? sheet.rowCount;
        const viewedBefore = new Set(rows.filter(([id]) => sheet.rows.get(id)?.viewed).map(([id]) => id));
        sheet.place(top, rows.map(([id, cells]) => ({ id, cells })));
        for (const [id] of rows) {
            const row = sheet.rows.get(id);
            row.viewed = viewed || viewedBefore.has(id);
            this.asked.delete(`${sheetId}/${row.position}`);
            for (const column of row.cells.keys()) {
                this.#register(sheet, row, column);
            }
        }
        this.indexes.delete(sheetId);
        this.#touchRows(sheet, rows.map(([id]) => id));
        this.#retryWaiting();
    }

    /** Units written by an edit, here or elsewhere. */
    write(units) {
        for (const { key, value } of units) {
            this.model.write(key, value);
            const [sheetId, rowId, column] = key.split('/');
            const sheet = this.model.sheet(sheetId);
            const row = sheet?.rows.get(rowId);
            if (!row || column === undefined || column.includes('#')) {
                continue;
            }
            row.viewed = true;
            this.#register(sheet, row, column);
            if (this.formulas.has(key)) {
                this.#locateRows(this.formulas.get(key));
                this.dirty.add(key);
            }
            this.#markDependents(sheet, rowId, column, row.position);
        }
        this.#forgetTotals(new Set(units.map(({ key }) => key.split('/')[0])));
    }

    /** Rows, columns or sheets came, went or moved. */
    apply(op) {
        const sheet = this.model.sheet(op.sheet);
        // A formula calculated here has its own result, and taking over another tab's would hide that it has changed.
        this.model.apply(op, key => !this.formulas.has(key));
        if (op.op === 'results' && sheet) {
            for (const [rowId, column] of op.cells) {
                const row = sheet.rows.get(rowId);
                if (row && !row.viewed) {
                    this.#markDependents(sheet, rowId, column, row.position);
                }
            }
            return;
        }
        this.indexes.clear();
        for (const [key, formula] of this.formulas) {
            const owner = this.model.sheet(formula.sheet);
            if (!owner?.rows.has(formula.row) || !owner.columnIndexes.has(formula.column)) {
                this.#unregister(key);
            } else if (formula.usesPositions || formula.nodes.some(node => (node.sheet ?? formula.sheet) === op.sheet)) {
                this.dirty.add(key);
            }
        }
        this.asked.clear();
        this.#forgetTotals(new Set([op.sheet]));
    }

    /** Answers the request with this token, unless a change has made it out of date. */
    setTotal(key, token, total) {
        if (this.totals.get(key) === token) {
            this.totals.set(key, total ?? ERRORS['#LIMIT!']);
            this.#retryWaiting();
        }
    }

    /** Answers `locate`: the row has been placed by now, or it doesn't exist. */
    setLocated(sheetId, rowId) {
        if (this.unlocated.delete(`${sheetId}/${rowId}`)) {
            this.indexes.delete(sheetId);
            this.#retryWaiting();
        }
    }

    #retryWaiting() {
        this.waiting.forEach(key => this.dirty.add(key));
        this.waiting.clear();
    }

    // A formula from another tab can name rows this one has never heard of. Only the server knows whether they exist.
    #locateRows({ sheet: own, nodes }) {
        for (const node of nodes) {
            const sheet = this.model.sheet(node.sheet ?? own);
            for (const rowId of node.type === 'cell' ? [node.row] : [node.from.row, node.to.row]) {
                const key = `${sheet?.id}/${rowId}`;
                if (sheet && rowId !== '*' && sheet.positionOf(rowId) === null && !this.unlocated.has(key)) {
                    this.unlocated.add(key);
                    this.locate(sheet.id, rowId);
                }
            }
        }
    }

    /** Calculates what is out of date. Returns `[[sheet, row, column, { v, e }]]` for the cells whose result changed. */
    recalculate() {
        const { order, cyclic } = this.#plan();
        this.dirty.clear();
        const changed = [];
        for (const key of order) {
            this.#calculate(key, changed);
        }
        for (const key of cyclic) {
            this.#store(key, ERRORS['#CYCLE!'], changed);
        }
        return changed;
    }

    #calculate(key, changed) {
        const formula = this.formulas.get(key);
        if (!formula) {
            return;
        }
        if (formula.nodes.some(node => node.type === 'cell' && this.waiting.has(`${node.sheet ?? formula.sheet}/${node.row}/${node.column}`))) {
            this.waiting.add(key);
            return;
        }
        try {
            this.#store(key, formula.tree instanceof FormulaError ? formula.tree : evaluate(formula.tree, this.#environment(formula)), changed);
        } catch (error) {
            if (!(error instanceof Missing)) {
                throw error;
            }
            this.waiting.add(key);
        }
    }

    #store(key, value, changed) {
        const formula = this.formulas.get(key);
        const cell = this.model.sheet(formula.sheet).rows.get(formula.row).cells.get(formula.column);
        const result = value instanceof FormulaError ? { v: null, e: value.code } : { v: value, e: null };
        if (!cell.fresh || cell.v !== result.v || (cell.e ?? null) !== result.e) {
            Object.assign(cell, result, { fresh: true });
            changed.push([formula.sheet, formula.row, formula.column, { f: cell.f, ...result }]);
        }
    }

    /** The dirty formulas and everything that depends on them, each after the ones it depends on. */
    #plan() {
        const incoming = new Map([...this.dirty].filter(key => this.formulas.has(key)).map(key => [key, 0]));
        const edges = new Map();
        const queue = [...incoming.keys()];
        for (let i = 0; i < queue.length; i++) {
            const formula = this.formulas.get(queue[i]);
            const next = this.#dependentsOf(this.model.sheet(formula.sheet), formula.row, formula.column, this.model.sheet(formula.sheet).positionOf(formula.row));
            edges.set(queue[i], next);
            for (const key of next) {
                if (!incoming.has(key)) {
                    incoming.set(key, 0);
                    queue.push(key);
                }
                incoming.set(key, incoming.get(key) + 1);
            }
        }
        const order = queue.filter(key => incoming.get(key) === 0);
        for (let i = 0; i < order.length; i++) {
            for (const key of edges.get(order[i])) {
                incoming.set(key, incoming.get(key) - 1);
                if (incoming.get(key) === 0) {
                    order.push(key);
                }
            }
        }
        const done = new Set(order);
        return { order, cyclic: queue.filter(key => !done.has(key)) };
    }

    #register(sheet, row, column) {
        const key = `${sheet.id}/${row.id}/${column}`;
        const source = row.cells.get(column)?.f;
        const before = this.formulas.get(key);
        if (before && before.source === source) {
            return;
        }
        this.#unregister(key);
        if (!source || !row.viewed) {
            return;
        }
        let tree;
        try {
            tree = parse(source);
        } catch (error) {
            tree = error instanceof FormulaError ? error : ERRORS['#ERROR!'];
        }
        const nodes = tree instanceof FormulaError ? [] : references(tree);
        const formula = { source, sheet: sheet.id, row: row.id, column, tree, nodes, entries: [], isVolatile: !(tree instanceof FormulaError) && isVolatile(tree), usesPositions: /\b(ROW|COLUMN)\(/i.test(source) };
        this.formulas.set(key, formula);
        for (const node of nodes) {
            const target = node.sheet ?? sheet.id;
            if (node.type === 'cell') {
                add(this.dependents, `${target}/${node.row}/${node.column}`, key);
            } else {
                const entry = { key, node, target, filed: null };
                add(this.ranges, target, entry);
                formula.entries.push(entry);
                this.#file(this.indexes.get(target), entry);
            }
        }
        this.dirty.add(key);
    }

    #unregister(key) {
        const formula = this.formulas.get(key);
        if (!formula) {
            return;
        }
        this.formulas.delete(key);
        this.dirty.delete(key);
        this.waiting.delete(key);
        for (const node of formula.nodes) {
            const target = node.sheet ?? formula.sheet;
            if (node.type === 'cell') {
                this.dependents.get(`${target}/${node.row}/${node.column}`)?.delete(key);
            }
        }
        for (const entry of formula.entries) {
            this.ranges.get(entry.target)?.delete(entry);
            entry.filed && this.indexes.get(entry.target)?.remove(entry.filed);
        }
    }

    #file(index, entry) {
        const sheet = index && this.model.sheet(entry.target);
        const bounds = sheet && this.#bounds(sheet, entry.node);
        entry.filed = bounds ? index.add(entry, bounds) : null;
    }

    #indexOf(sheet) {
        let index = this.indexes.get(sheet.id);
        if (!index) {
            index = new RangeIndex();
            this.indexes.set(sheet.id, index);
            this.ranges.get(sheet.id)?.forEach(entry => this.#file(index, entry));
        }
        return index;
    }

    #dependentsOf(sheet, rowId, column, position) {
        const found = new Set(this.dependents.get(`${sheet.id}/${rowId}/${column}`));
        for (const { key } of this.#indexOf(sheet).at(position, sheet.columnIndexes.get(column))) {
            found.add(key);
        }
        return found;
    }

    #markDependents(sheet, rowId, column, position) {
        this.#dependentsOf(sheet, rowId, column, position).forEach(key => this.dirty.add(key));
    }

    #touchRows(sheet, rowIds) {
        const positions = rowIds.map(id => sheet.positionOf(id));
        const top = Math.min(...positions);
        const bottom = Math.max(...positions);
        for (const { key, node } of this.ranges.get(sheet.id) ?? []) {
            const bounds = this.#bounds(sheet, node);
            if (bounds && bounds.top <= bottom && bounds.bottom >= top) {
                this.dirty.add(key);
            }
        }
        for (const id of rowIds) {
            for (const column of sheet.rows.get(id).cells.keys()) {
                this.dependents.get(`${sheet.id}/${id}/${column}`)?.forEach(key => this.dirty.add(key));
            }
        }
    }

    #bounds(sheet, { from, to }) {
        if (!sheet) {
            return null;
        }
        const [left, right] = [sheet.columnIndexes.get(from.column), sheet.columnIndexes.get(to.column)];
        const whole = from.row === '*';
        const [top, bottom] = whole ? [0, sheet.rowCount - 1] : [sheet.positionOf(from.row), sheet.positionOf(to.row)];
        if (left === undefined || right === undefined || top === null || bottom === null || (to.row === '*') !== whole) {
            return null;
        }
        return { left: Math.min(left, right), right: Math.max(left, right), top: Math.min(top, bottom), bottom: Math.max(top, bottom) };
    }

    #environment(formula) {
        const sheetOf = node => this.model.sheet(node.sheet ?? formula.sheet) ?? raise(ERRORS['#REF!']);
        const missing = (sheet, rowIds) => raise(rowIds.some(id => this.unlocated.has(`${sheet.id}/${id}`)) ? new Missing() : ERRORS['#REF!']);
        const resolve = node => {
            const sheet = sheetOf(node);
            const column = sheet.columnIndexes.get(node.column);
            const row = sheet.positionOf(node.row);
            return column === undefined || row === null ? missing(sheet, [node.row]) : { sheet, row, column };
        };
        return {
            cell: node => {
                const { sheet, row } = resolve(node);
                return this.#valueIn(this.#row(sheet, row), node.column);
            },
            range: node => {
                const sheet = sheetOf(node);
                const bounds = this.#bounds(sheet, node) ?? missing(sheet, [node.from.row, node.to.row]);
                const [height, width] = [bounds.bottom - bounds.top + 1, bounds.right - bounds.left + 1];
                if (height * width > MAX_FORMULA_CELLS) {
                    raise(ERRORS['#LIMIT!']);
                }
                this.#requireRows(sheet, bounds.top, bounds.bottom);
                return { height, width, at: (row, column) => this.#valueIn(sheet.at(bounds.top + row), sheet.columns[bounds.left + column].id) };
            },
            total: node => {
                const sheet = sheetOf(node);
                const bounds = this.#bounds(sheet, node);
                if (!bounds || (bounds.bottom - bounds.top + 1) * (bounds.right - bounds.left + 1) <= MAX_FORMULA_CELLS) {
                    return null;
                }
                return this.#total(sheet, bounds);
            },
            position: node => node ? node.type === 'cell' ? resolve(node) : resolve(node.from) : { row: this.model.sheet(formula.sheet).positionOf(formula.row), column: this.model.sheet(formula.sheet).columnIndexes.get(formula.column) },
        };
    }

    #total(sheet, { top, bottom, left, right }) {
        const key = `${sheet.id} ${top} ${bottom} ${left} ${right}`;
        const total = this.totals.get(key);
        if (total instanceof FormulaError) {
            throw total;
        }
        if (typeof total === 'object') {
            return total;
        }
        if (total === undefined) {
            this.totals.set(key, ++this.#token);
            this.askTotal({ key, token: this.#token, sheet: sheet.id, top, bottom, columns: sheet.columns.slice(left, right + 1).map(column => column.id) });
        }
        throw new Missing();
    }

    #forgetTotals(sheetIds) {
        for (const key of this.totals.keys()) {
            if (sheetIds.has(key.split(' ')[0])) {
                this.totals.delete(key);
            }
        }
        for (const [key, formula] of this.formulas) {
            if (formula.nodes.some(node => node.type === 'range' && sheetIds.has(node.sheet ?? formula.sheet) && this.#isLarge(node, formula))) {
                this.dirty.add(key);
            }
        }
    }

    #isLarge(node, formula) {
        const bounds = this.#bounds(this.model.sheet(node.sheet ?? formula.sheet), node);
        return bounds && (bounds.bottom - bounds.top + 1) * (bounds.right - bounds.left + 1) > MAX_FORMULA_CELLS;
    }

    #row(sheet, position) {
        this.#requireRows(sheet, position, position);
        return sheet.at(position);
    }

    #requireRows(sheet, top, bottom) {
        let [from, to] = [null, null];
        for (let position = top; position <= bottom; position++) {
            if (!sheet.at(position)) {
                from ??= position;
                to = position;
            }
        }
        if (from === null) {
            return;
        }
        if (!this.asked.has(`${sheet.id}/${from}`)) {
            const end = Math.min(Math.max(to, from + READ_AHEAD), sheet.rowCount - 1);
            for (let position = from; position <= end; position++) {
                this.asked.add(`${sheet.id}/${position}`);
            }
            this.need(sheet.id, from, end);
        }
        throw new Missing();
    }

    #valueIn(row, column) {
        const cell = row.cells.get(column);
        return cell?.e ? ERRORS[cell.e] ?? ERRORS['#ERROR!'] : cell?.v ?? null;
    }
}

function add(map, key, value) {
    if (!map.has(key)) {
        map.set(key, new Set());
    }
    map.get(key).add(value);
}

function raise(error) {
    throw error;
}
