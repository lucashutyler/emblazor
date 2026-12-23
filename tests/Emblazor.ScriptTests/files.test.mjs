import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fromR1C1, readText, write } from '../../src/Emblazor/wwwroot/components/spreadsheet/clipboard.js';
import { decodeStream } from '../../src/Emblazor/wwwroot/components/spreadsheet/csv-file.js';
import { detectDelimiter, field, rows } from '../../src/Emblazor/wwwroot/components/spreadsheet/csv.js';
import { CellFormat } from '../../src/Emblazor/wwwroot/components/spreadsheet/format.js';
import { columnName } from '../../src/Emblazor/wwwroot/components/spreadsheet/references.js';

const csv = (text, delimiter) => [...rows(text, delimiter)];

test('quoted fields hold delimiters, quotes and line breaks', () => {
    assert.deepEqual(csv('a,"b,c","say ""hi""","two\r\nlines"\r\n1,,\n'), [['a', 'b,c', 'say "hi"', 'two\nlines'], ['1', '', '']]);
    assert.deepEqual(csv('"never closed, at all'), [['never closed, at all']]);
});

test('the delimiter is told from the first lines, or declared', () => {
    assert.equal(detectDelimiter('a;b;c\n1,5;2,5;3,5\n'), ';');
    assert.equal(detectDelimiter('a\tb\n1\t2\n'), '\t');
    assert.equal(detectDelimiter('just text\nmore text\n'), ',');
    assert.equal(detectDelimiter('sep=|\na|b\n'), '|');
    assert.deepEqual(csv('sep=|\r\na|b', '|'), [['a', 'b']]);
});

async function decode(...pieces) {
    let text = '';
    for await (const piece of decodeStream(pieces.map(piece => new Uint8Array(piece)))) {
        text += piece;
    }
    return text;
}

test('files are read in the encoding they were written in', async () => {
    assert.equal(await decode([0xef, 0xbb, 0xbf, 0x61]), 'a');
    assert.equal(await decode([0xff, 0xfe, 0x61, 0x00]), 'a');
    assert.equal(await decode([0x63, 0x61, 0x66, 0xe9]), 'café');
    // A character cut in two, and ASCII before the first byte that gives the encoding away.
    assert.equal(await decode([0x61, 0xc3], [0xa9, 0x62]), 'aéb');
    assert.equal(await decode([0x61, 0x62], [0xe9], [0x63]), 'abéc');
    assert.equal(await decode([0xff, 0xfe, 0x61], [0x00, 0x62, 0x00]), 'ab');
});

test('what a spreadsheet would run as a formula is exported as text', () => {
    assert.equal(field('=cmd()'), "'=cmd()");
    assert.equal(field('@SUM(A1)'), "'@SUM(A1)");
    assert.equal(field('-12.5'), '-12.5');
    assert.equal(field('a "b", c'), '"a ""b"", c"');
});

test('a copied block reads back the same, line breaks included', () => {
    const grid = [['a', 'two\nlines'], ['say "x"', '']].map(line => line.map(text => ({ cell: { v: text }, text })));
    assert.deepEqual(readText(write(grid, 'id').text).map(line => line.map(cell => cell.text)), [['a', 'two\nlines'], ['say "x"', '']]);
    assert.ok(!write([[{ cell: { v: '<img src=x>' }, text: '<img src=x>' }]], 'id').html.includes('<img'));
});

test('relative references from other spreadsheets become names', () => {
    assert.equal(fromR1C1('=SUM(R[-3]C:R[-1]C)', 4, 1, columnName), '=SUM(B2:B4)');
});

const typed = (language, currency, cases) => {
    const format = new CellFormat(language, currency);
    for (const [text, value, kind] of cases) {
        const { v, s } = format.parse(text);
        assert.deepEqual([text, v, s?.number], [text, value, kind]);
    }
};

test('typed text becomes numbers, money, percentages and dates in the language of the page', () => {
    typed('en-US', 'USD', [['1,234.5', 1234.5, 'number'], ['$5', 5, 'currency'], ['12.5%', 0.125, 'percent'], ['(3)', -3, undefined], ['2/29/2024', 45351, 'date'], ['2/30/2024', '2/30/2024', undefined], ['1,23', '1,23', undefined], ["'007", '007', undefined], ['007', 7, undefined], ['TRUE', true, undefined]]);
    typed('de-DE', 'EUR', [['1.234,5', 1234.5, 'number'], ['29.2.2024', 45351, 'date'], ['0,5', 0.5, undefined]]);
});

test('a cell is edited as something that parses back to the same', () => {
    const format = new CellFormat('en-US', 'USD');
    for (const cell of [{ v: '007' }, { v: "'quoted" }, { v: '=not a formula' }, { v: 0.1 + 0.2 }, { v: 45351, s: { number: 'date' } }, { v: 0.125, s: { number: 'percent' } }, { v: 'plain' }]) {
        const back = format.parse(format.editable(cell)).v;
        assert.ok(typeof cell.v === 'number' ? Math.abs(back - cell.v) < 1e-14 : back === cell.v, `${cell.v} came back as ${back}`);
    }
});

test('binary fractions leave no trace in an unformatted cell', () => {
    const format = new CellFormat('en-US', 'USD');
    assert.equal(format.display({ v: 633.52 - 678.32 }), '-44.8');
    assert.equal(format.display({ v: 12345678901234 }), '12345678901234');
});

test('a negative number is exported as a number however it is written', () => {
    assert.equal(field('-1,234.50', true), '"-1,234.50"');
    assert.equal(field('-$5.00', true), '-$5.00');
    assert.equal(field('-5%'), "'-5%");
});
