import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Engine } from '../../src/KindlingUI/wwwroot/components/spreadsheet/engine.js';

const columns = ['a', 'b', 'c'].map(id => ({ id }));

function open(rows, { rowCount = rows.length, viewed = true } = {}) {
    const asked = [];
    const totals = [];
    const engine = new Engine([{ id: 's', name: 'S', rowCount, columns }], { need: (sheet, from, to) => asked.push([from, to]), total: request => totals.push(request) });
    engine.place('s', 0, rows.map((cells, i) => [`r${i + 1}`, cells]), viewed);
    return { engine, asked, totals };
}

const write = (engine, key, value) => {
    engine.write([{ key: `s/${key}`, value }]);
    return Object.fromEntries(engine.recalculate().map(([, row, column, { v, e }]) => [`${row}/${column}`, e ?? v]));
};

test('an edit recalculates only what depends on it, in order', () => {
    const { engine } = open([{ a: { v: 1 }, b: { f: '={a.r1}+1' }, c: { f: '={b.r1}+1' } }, { a: { f: '=5+5' } }]);
    engine.recalculate();

    assert.deepEqual(write(engine, 'r1/a', { v: 10 }), { 'r1/b': 11, 'r1/c': 12 });
});

test("another tab's stored result doesn't hide a change from this one", () => {
    const { engine } = open([{ a: { v: 1 }, b: { f: '={a.r1}*2' } }]);
    engine.recalculate();

    engine.write([{ key: 's/r1/a', value: { v: 50 } }]);
    engine.apply({ op: 'results', sheet: 's', cells: [['r1', 'b', { f: '={a.r1}*2', v: 100 }]] });

    assert.deepEqual(engine.recalculate().map(([, , column, { v }]) => [column, v]), [['b', 100]]);
});

test('a cycle is an error, and breaking it recovers', () => {
    const { engine } = open([{ a: { f: '={b.r1}' }, b: { f: '={a.r1}' } }]);
    assert.ok(engine.recalculate().every(([, , , { e }]) => e === '#CYCLE!'));

    assert.deepEqual(write(engine, 'r1/b', { v: 3 }), { 'r1/a': 3 });
});

test('rows that are not loaded are asked for, and the formula waits', () => {
    const { engine, asked } = open([{ a: { f: '=SUM({b.r1}:{b.r3})' }, b: { v: 1 } }], { rowCount: 3 });
    engine.model.sheet('s').remember({ r3: 2 });
    assert.deepEqual(engine.recalculate(), []);
    assert.deepEqual(asked, [[1, 2]]);

    engine.place('s', 1, [['r2', { b: { v: 2 } }], ['r3', { b: { v: 3 } }]], false);
    assert.equal(engine.recalculate()[0][3].v, 6);
});

test('a total over a range too large to load is asked of the store', () => {
    const { engine, totals } = open([{ a: { f: '=SUM({b.*}:{b.*})' } }], { rowCount: 500000 });
    engine.recalculate();
    assert.equal(totals.length, 1);

    engine.setTotal(totals[0].key, { sum: 42, count: 2, min: 20, max: 22 });
    assert.equal(engine.recalculate()[0][3].v, 42);
});

test('deleting a row a formula refers to makes it a reference error', () => {
    const { engine } = open([{ a: { v: 1 } }, { a: { f: '={a.r1}' } }]);
    engine.recalculate();
    engine.apply({ op: 'deleteRows', sheet: 's', rows: ['r1'] });

    assert.equal(engine.recalculate()[0][3].e, '#REF!');
});
