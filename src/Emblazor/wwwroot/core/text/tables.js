import { newBlock } from './block-model.js';
import { at } from './surface.js';

export const TABLE_COMMANDS = [['insertRowAbove', 'insertRowBelow', 'insertColumnLeft', 'insertColumnRight'], ['deleteRows', 'deleteColumns', 'headerRow', 'deleteTable']];

const MAX_ROWS = 200;
const MAX_COLUMNS = 30;

export function newTable(rows = 3, columns = 3) {
    return newBlock('table', { table: { header: true, rows: Array.from({ length: rows }, () => Array.from({ length: columns }, () => [])) } });
}

/** Changes the table the caret is in. Returns false when it isn't in one. */
export function changeTable(surface, command) {
    const { id, cell } = surface.range?.focus ?? {};
    const block = surface.model.get(id);
    if (block?.kind !== 'table') {
        return false;
    }
    const [r, c] = cell ?? [block.table.rows.length - 1, block.table.rows[0].length - 1];
    surface.run(draft => {
        const { table } = draft.get(id);
        const { rows, header } = table;
        const isFull = /Row/.test(command) ? rows.length >= MAX_ROWS : rows[0].length >= MAX_COLUMNS;
        const go = (row, column) => ({ id, cell: [Math.max(0, row), Math.max(0, column)], offset: 0 });
        const addRow = (index, caret) => change({ rows: rows.toSpliced(index, 0, rows[0].map(() => [])) }, caret);
        const addColumn = (index, caret) => change({ rows: rows.map(row => row.toSpliced(index, 0, [])) }, caret);
        const change = (next, caret) => {
            draft.set({ ...block, table: { ...table, ...next } });
            return caret;
        };
        if (command.startsWith('insert') && isFull) {
            return undefined;
        }
        switch (command) {
            case 'insertRowAbove': return addRow(r, go(r, c));
            case 'insertRowBelow': return addRow(r + 1, go(r + 1, c));
            case 'insertColumnLeft': return addColumn(c, go(r, c));
            case 'insertColumnRight': return addColumn(c + 1, go(r, c + 1));
            case 'headerRow': return change({ header: header ? undefined : true }, surface.range);
            case 'deleteRows':
                if (rows.length > 1) {
                    return change({ rows: rows.toSpliced(r, 1) }, go(Math.min(r, rows.length - 2), c));
                }
                break;
            case 'deleteColumns':
                if (rows[0].length > 1) {
                    return change({ rows: rows.map(row => row.toSpliced(c, 1)) }, go(r, Math.min(c, rows[0].length - 2)));
                }
                break;
        }
        const { id: next } = draft.insertAfter(id, newBlock());
        draft.remove(id);
        return at(next, 0);
    });
    return true;
}
