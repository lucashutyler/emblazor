import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { test } from 'node:test';
import { decode, detectDelimiter, rows } from '../../src/KindlingUI/wwwroot/components/spreadsheet/csv.js';

const files = new URL('../KindlingUI.BrowserTests/Fixtures/files/', import.meta.url);

for (const expected of readdirSync(files).filter(name => name.endsWith('.expected'))) {
    const name = expected.replace(/\.expected$/, '');
    test(`${name} is read as expected`, () => {
        const text = decode(readFileSync(new URL(name, files)));
        const lines = [...rows(text, detectDelimiter(text))].map(row => `${row.join('|').replaceAll('\n', '\\n')}\n`);
        assert.equal(lines.join(''), readFileSync(new URL(expected, files), 'utf8'));
    });
}
