import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { test } from 'node:test';
import { openCsv } from '../../src/Emblazor/wwwroot/components/spreadsheet/csv-file.js';

const files = new URL('../Emblazor.BrowserTests/Fixtures/files/', import.meta.url);

async function read(pieces) {
    const csv = await openCsv(pieces);
    const found = [];
    for await (const row of csv.rows()) {
        found.push(row);
    }
    return found;
}

async function* cut(bytes, size) {
    for (let i = 0; i < bytes.length; i += size) {
        yield bytes.subarray(i, i + size);
    }
}

// Past the head that the shape is read from, so that pieces are cut in the middle of rows.
const long = (row, times) => Buffer.from(row.repeat(times));

test('rows come out the same however the file is cut into pieces', async () => {
    const row = 'a,"b ""quoted"", with\r\nbreaks",ü €\r\n';
    const bytes = long(row, 8000);
    const expected = ['a', 'b "quoted", with\nbreaks', 'ü €'];

    for (const size of [1021, 4096, bytes.length]) {
        const found = await read(cut(bytes, size));
        assert.equal(found.length, 8000);
        assert.ok(found.every(r => r.join('\u0000') === expected.join('\u0000')), `pieces of ${size}`);
    }
});

test('the files of the corpus read the same a few bytes at a time', async () => {
    for (const name of readdirSync(files).filter(n => n.endsWith('.expected')).map(n => n.slice(0, -'.expected'.length))) {
        const bytes = readFileSync(new URL(name, files));
        assert.deepEqual(await read(cut(bytes, 5)), await read(cut(bytes, bytes.length)), name);
    }
});

test('the first rows are read before the file has all arrived', async () => {
    let asked = 0;
    async function* slow() {
        for (; asked < 100; asked++) {
            yield Buffer.from('x,y\n'.repeat(20000));
        }
    }
    const csv = await openCsv(slow());
    const { value } = await csv.rows().next();

    assert.deepEqual(value, ['x', 'y']);
    assert.ok(asked < 10, `${asked} pieces were read first`);
});

test('a field longer than the head is kept whole', async () => {
    const text = 'z'.repeat(1_000_000);
    const found = await read(cut(Buffer.from(`a,"${text}"\nb,c\n`), 65536));

    assert.equal(found[0][1], text);
    assert.deepEqual(found[1], ['b', 'c']);
});
