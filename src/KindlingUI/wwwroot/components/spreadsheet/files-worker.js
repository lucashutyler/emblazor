import { decode, detectDelimiter, rows } from './csv.js';
import { CellFormat } from './format.js';

const CHUNK = 500;
const MAX_COLUMNS = 1000;
const MAX_TEXT = 32767;

// Reads a dropped or chosen file off the main thread and hands it over in pieces, each on request, so that a large
// import neither freezes the page nor fills memory faster than it can be saved.
let next;

onmessage = async ({ data }) => {
    if (data.type === 'next') {
        next?.();
        return;
    }
    try {
        const bytes = new Uint8Array(await data.file.arrayBuffer());
        await (data.kind === 'csv' ? readCsv(bytes, data) : readNative(bytes));
        postMessage({ type: 'end' });
    } catch {
        postMessage({ type: 'error' });
    }
};

async function hand(message) {
    const asked = new Promise(resolve => {
        next = resolve;
    });
    postMessage(message);
    await asked;
}

async function readCsv(bytes, { language, currency }) {
    const text = decode(bytes);
    if (text.slice(0, 8192).includes('\0')) {
        throw new Error('Not text.');
    }
    const delimiter = detectDelimiter(text);
    let width = 1;
    let sampled = 0;
    for (const row of rows(text, delimiter)) {
        width = Math.max(width, row.length);
        if (++sampled === 1000) {
            break;
        }
    }
    let dropped = width > MAX_COLUMNS;
    width = Math.min(width, MAX_COLUMNS);
    const format = new CellFormat(language, currency);
    await hand({ type: 'sheet', columns: Array.from({ length: Math.max(width, 26) }, () => ({})) });
    let part = [];
    for (const row of rows(text, delimiter)) {
        dropped ||= row.length > width || row.some(value => value.length > MAX_TEXT);
        // A formula in a file is text here: nobody typed it into this sheet.
        part.push({ cells: row.slice(0, width).map(value => value.startsWith('=') ? value.slice(0, MAX_TEXT) : wire(format.parse(value.slice(0, MAX_TEXT)))) });
        if (part.length === CHUNK) {
            await hand({ type: 'rows', rows: part });
            part = [];
        }
    }
    if (part.length > 0) {
        await hand({ type: 'rows', rows: part });
    }
    if (dropped) {
        postMessage({ type: 'dropped' });
    }
}

const wire = cell => cell.s ? cell : cell.v;

async function readNative(bytes) {
    const book = JSON.parse(new TextDecoder().decode(bytes));
    if (book?.format !== 'kindling-workbook' || book.version !== 1 || !Array.isArray(book.sheets)) {
        throw new Error('Not a workbook.');
    }
    const isId = id => typeof id === 'string' && /^[\w-]{1,40}$/.test(id);
    for (const sheet of book.sheets) {
        const columns = sheet.columns.map(({ id, width }) => ({ id, width: Number.isInteger(width) ? width : null }));
        if (!isId(sheet.id) || columns.length === 0 || columns.length > MAX_COLUMNS || !columns.every(column => isId(column.id)) || typeof sheet.name !== 'string' || !sheet.rows.every(row => isId(row.id))) {
            throw new Error('Not a workbook.');
        }
        await hand({ type: 'sheet', source: sheet.id, name: sheet.name.slice(0, 80), columns, frozenRows: sheet.frozenRows | 0, frozenColumns: sheet.frozenColumns | 0 });
        for (let i = 0; i < sheet.rows.length; i += CHUNK) {
            const part = sheet.rows.slice(i, i + CHUNK).map(row => ({ id: row.id, height: Number.isInteger(row.height) ? row.height : null, cells: columns.map(column => row.cells[column.id] ?? null) }));
            await hand({ type: 'rows', rows: part });
        }
    }
}
