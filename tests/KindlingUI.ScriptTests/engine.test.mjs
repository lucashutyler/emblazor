import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Engine } from '../../src/KindlingUI/wwwroot/components/spreadsheet/engine.js';

const columns = ['a', 'b', 'c'].map(id => ({ id }));

function open(rows, { rowCount = rows.length, viewed = true } = {}) {
    const asked = [];
    const totals = [];
    const located = [];
    const engine = new Engine([{ id: 's', name: 'S', rowCount, columns }], { need: (sheet, from, to) => asked.push([from, to]), total: request => totals.push(request), locate: (sheet, row) => located.push(row) });
    engine.place('s', 0, rows.map((cells, i) => [`r${i + 1}`, cells]), viewed);
    return { engine, asked, totals, located };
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

    engine.setTotal(totals[0].key, totals[0].token, { sum: 42, count: 2, min: 20, max: 22 });
    assert.equal(engine.recalculate()[0][3].v, 42);
});

test('deleting a row a formula refers to makes it a reference error', () => {
    const { engine } = open([{ a: { v: 1 } }, { a: { f: '={a.r1}' } }]);
    engine.recalculate();
    engine.apply({ op: 'deleteRows', sheet: 's', rows: ['r1'] });

    assert.equal(engine.recalculate()[0][3].e, '#REF!');
});

test('every kind of range is found from a cell in it, also after rows have moved', () => {
    const rows = Array.from({ length: 5000 }, (_, i) => ({ a: { v: 1 }, ...(i === 0 ? { b: { f: '=SUM({a.r2}:{a.r4})' }, c: { f: '=SUM({a.*}:{a.*})' } } : i === 1 ? { b: { f: '=SUM({a.r1}:{a.r4900})' } } : {}) }));
    const { engine } = open(rows);
    engine.recalculate();

    assert.deepEqual(write(engine, 'r3/a', { v: 11 }), { 'r1/b': 13, 'r1/c': 5010, 'r2/b': 4910 });
    assert.deepEqual(write(engine, 'r4950/a', { v: 2 }), { 'r1/c': 5011 });

    engine.apply({ op: 'insertRows', sheet: 's', at: 0, rows: Array.from({ length: 40 }, (_, i) => `n${i}`) });
    engine.recalculate();
    assert.deepEqual(write(engine, 'r3/a', { v: 1 }), { 'r1/b': 3, 'r1/c': 5001, 'r2/b': 4900 });
});

test('a formula that is replaced no longer follows its old range', () => {
    const { engine } = open([{ a: { v: 1 }, b: { f: '=SUM({a.r1}:{a.r2})' } }, { a: { v: 2 } }]);
    engine.recalculate();

    write(engine, 'r1/b', { f: '=SUM({a.r2}:{a.r2})' });

    assert.deepEqual(write(engine, 'r1/a', { v: 9 }), {});
    assert.deepEqual(write(engine, 'r2/a', { v: 5 }), { 'r1/b': 5 });
});

test('an answer about a total from before an edit is ignored', () => {
    const { engine, totals } = open([{ a: { f: '=SUM({b.*}:{b.*})' } }], { rowCount: 500000 });
    engine.recalculate();
    write(engine, 'r1/b', { v: 5 });
    assert.equal(totals.length, 2);

    engine.setTotal(totals[0].key, totals[0].token, { sum: 1, count: 1, min: 1, max: 1 });
    assert.deepEqual(engine.recalculate(), []);
    engine.setTotal(totals[1].key, totals[1].token, { sum: 6, count: 2, min: 1, max: 5 });
    assert.equal(engine.recalculate()[0][3].v, 6);
});

test('starting over forgets rows that other people have changed', () => {
    const { engine, asked } = open([{ a: { f: '=SUM({b.r1}:{b.r2})' }, b: { v: 1 } }, { b: { v: 2 } }]);
    engine.recalculate();

    engine.reset([{ id: 's', name: 'S', rowCount: 2, columns }]);
    engine.model.sheet('s').remember({ r2: 1 });
    engine.place('s', 0, [['r1', { a: { f: '=SUM({b.r1}:{b.r2})', v: 3 }, b: { v: 1 } }]], true);
    assert.deepEqual(engine.recalculate(), []);
    assert.deepEqual(asked, [[1, 1]]);
    engine.place('s', 1, [['r2', { b: { v: 20 } }]], false);
    assert.equal(engine.recalculate()[0][3].v, 21);
});

test('a formula naming a row nobody here has seen waits to hear whether it exists', () => {
    const { engine, located } = open([{ a: { v: 1 } }], { rowCount: 50 });
    assert.deepEqual(write(engine, 'r1/b', { v: 7, f: '={a.far}+{a.gone}' }), {});
    assert.deepEqual(located, ['far', 'gone']);

    engine.place('s', 40, [['far', { a: { v: 7 } }]], false);
    engine.setLocated('s', 'far');
    assert.deepEqual(engine.recalculate(), []);
    engine.setLocated('s', 'gone');
    assert.equal(engine.recalculate()[0][3].e, '#REF!');
});

test('deleting a sheet leaves the formulas that used it in error, not out of date', () => {
    const { engine } = open([{ a: { f: '=SUM({t!x.*}:{x.*})' } }]);
    engine.apply({ op: 'insertSheet', sheet: 't', name: 'T', columns: ['x'] });
    engine.recalculate();
    engine.apply({ op: 'deleteSheet', sheet: 't' });
    assert.equal(engine.recalculate()[0][3].e, '#REF!');
});
