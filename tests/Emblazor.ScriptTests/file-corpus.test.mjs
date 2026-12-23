import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { test } from 'node:test';
import { openCsv } from '../../src/Emblazor/wwwroot/components/spreadsheet/csv-file.js';

const files = new URL('../Emblazor.BrowserTests/Fixtures/files/', import.meta.url);

async function* inPieces(bytes, size) {
    for (let i = 0; i < bytes.length; i += size) {
        yield bytes.subarray(i, i + size);
    }
}

async function read(bytes, size) {
    const csv = await openCsv(inPieces(bytes, size));
    let lines = '';
    for await (const row of csv.rows()) {
        lines += `${row.join('|').replaceAll('\n', '\\n')}\n`;
    }
    return lines;
}

for (const expected of readdirSync(files).filter(name => name.endsWith('.expected'))) {
    const name = expected.replace(/\.expected$/, '');
    test(`${name} is read as expected`, async () => {
        const bytes = readFileSync(new URL(name, files));
        assert.equal(await read(bytes, bytes.length), readFileSync(new URL(expected, files), 'utf8'));
    });
}
