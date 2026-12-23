import { openCsv } from './csv-file.js';
import { rows } from './csv.js';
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
        await (data.kind === 'csv' ? readCsv(data) : readNative(data.file));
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

// Not `for await` over the stream itself, which not every supported browser can do.
async function* chunksOf(file) {
    const reader = file.stream().getReader();
    for (let read = await reader.read(); !read.done; read = await reader.read()) {
        yield read.value;
    }
}

async function readCsv({ file, language, currency }) {
    const csv = await openCsv(chunksOf(file));
    if (csv.head.slice(0, 8192).includes('\0')) {
        throw new Error('Not text.');
    }
    let width = 1;
    let sampled = 0;
    for (const row of rows(csv.head, csv.delimiter)) {
        width = Math.max(width, row.length);
        if (++sampled === 1000) {
            break;
        }
    }
    let dropped = width > MAX_COLUMNS;
    // A row further down may be wider than any at the top, and the blank columns of a small sheet can take it.
    width = Math.min(Math.max(width, 26), MAX_COLUMNS);
    const format = new CellFormat(language, currency);
    await hand({ type: 'sheet', columns: Array.from({ length: width }, () => ({})) });
    let part = [];
    for await (const row of csv.rows()) {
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

// JSON can't be read in pieces without a parser of our own, so this one is read whole.
async function readNative(file) {
    const book = JSON.parse(await file.text());
    if (book?.format !== 'emblazor-workbook' || book.version !== 1 || !Array.isArray(book.sheets)) {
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
