import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Engine } from '../../src/KindlingUI/wwwroot/components/spreadsheet/engine.js';
import { WorkbookModel } from '../../src/KindlingUI/wwwroot/components/spreadsheet/model.js';
import { shift, shrinkRanges, toShown, toStored } from '../../src/KindlingUI/wwwroot/components/spreadsheet/references.js';

function info(rowCount, columns = 5) {
    return [{ id: 's1', name: 'Main', rowCount, columns: Array.from({ length: columns }, (_, i) => ({ id: `c${i + 1}` })) }, { id: 's2', name: 'Other sheet', rowCount: 2, columns: [{ id: 'x1' }] }];
}

/** Opens an engine over rows of values, where text starting with = is a formula in the usual notation. */
function open(rows, { columns = 5, viewed = true } = {}) {
    const shapes = info(rows.length, columns);
    const names = new WorkbookModel(shapes);
    names.sheet('s1').place(0, rows.map((_, i) => ({ id: `r${i + 1}`, cells: {} })));
    names.sheet('s2').place(0, [{ id: 'y1', cells: {} }, { id: 'y2', cells: {} }]);
    const asked = { rows: [], totals: [] };
    const engine = new Engine(shapes, { need: (...request) => asked.rows.push(request), total: request => asked.totals.push(request) });
    engine.place('s2', 0, [['y1', { x1: 40 }], ['y2', { x1: 2 }]], false);
    const stored = text => toStored(text, names, names.sheet('s1'));
    const wire = rows.map((row, y) => [`r${y + 1}`, Object.fromEntries(row.map((value, x) => [`c${x + 1}`, typeof value === 'string' && value.startsWith('=') ? { f: stored(value) } : value]).filter(([, value]) => value !== null))]);
    if (viewed) {
        engine.place('s1', 0, wire, true);
    }
    const value = (row, column) => {
        const cell = engine.model.sheet('s1').rows.get(`r${row}`)?.cells.get(`c${column}`);
        return cell?.e ?? cell?.v ?? null;
    };
    return { engine, asked, stored, wire, value };
}

const calculate = (formula, rows = []) => {
    const sheet = open([[null, null, null, null, formula], ...rows]);
    sheet.engine.recalculate();
    return sheet.value(1, 5);
};

const data = [['a', 10, true], ['b', 20, false], ['a', 30, true], ['B', '7', null]];

for (const [formula, expected] of [
    ['=1+2*3', 7], ['=(1+2)*3', 9], ['=2^3^2', 64], ['=-2^2', 4], ['=10%', 0.1], ['=1/0', '#DIV/0!'], ['="a"&1&TRUE', 'a1TRUE'],
    ['=1=1', true], ['="A"="a"', true], ['=2>10', false], ['="2">10', true], ['=""=A1', true], ['=0=A1', true],
    ['=SUM(B2:B5)', 60], ['=SUM(B2:B5,5,"3")', 68], ['=SUM(B:B)', 60], ['=COUNT(A2:C5)', 3], ['=COUNTA(A2:C5)', 11], ['=COUNTBLANK(A2:C5)', 1],
    ['=AVERAGE(B2:B4)', 20], ['=AVERAGE(A2:A5)', '#DIV/0!'], ['=MIN(B2:B4)', 10], ['=MAX(A2:A5)', 0], ['=MEDIAN(B2:B4,40)', 25],
    ['=STDEV(B2:B4)', 10], ['=LARGE(B2:B4,2)', 20], ['=RANK(20,B2:B4)', 2],
    ['=IF(B2>5,"yes",1/0)', 'yes'], ['=IF(FALSE,1)', false], ['=IFERROR(1/0,"oops")', 'oops'], ['=IFNA(MATCH("z",A2:A5,0),"none")', 'none'], ['=ISERROR(1/0)', true],
    ['=IFS(B2>50,"big",B2>5,"small")', 'small'], ['=SWITCH(2,1,"one",2,"two")', 'two'], ['=CHOOSE(2,"x","y")', 'y'],
    ['=AND(TRUE,1)', true], ['=OR(FALSE,0)', false], ['=NOT(1)', false],
    ['=SUMIF(A2:A5,"a",B2:B5)', 40], ['=SUMIF(B2:B5,">15")', 50], ['=COUNTIF(A2:A5,"b")', 2], ['=COUNTIF(A2:A5,"<>a")', 2], ['=SUMIFS(B2:B5,A2:A5,"a",C2:C5,TRUE)', 40], ['=COUNTIF(A2:A5,"?")', 4],
    ['=SUMPRODUCT(B2:B4,B2:B4)', 1400],
    ['=VLOOKUP("b",A2:B5,2,FALSE)', 20], ['=VLOOKUP(25,B2:B4,1)', 20], ['=VLOOKUP("z",A2:B5,2,FALSE)', '#N/A'], ['=INDEX(A2:B5,2,2)', 20], ['=MATCH(30,B2:B4,0)', 3], ['=XLOOKUP("b",A2:A5,B2:B5)', 20], ['=XLOOKUP("z",A2:A5,B2:B5,"-")', '-'],
    ['=ROUND(2.345,2)', 2.35], ['=ROUND(1.005,2)', 1.01], ['=ROUND(-2.5,0)', -3], ['=ROUNDDOWN(2.99,1)', 2.9], ['=MOD(-3,2)', 1], ['=INT(-1.5)', -2], ['=SQRT(-1)', '#NUM!'], ['=CEILING(7,5)', 10],
    ['=LEFT("héllo",2)', 'hé'], ['=MID("abcdef",2,3)', 'bcd'], ['=RIGHT("abc",2)', 'bc'], ['=LEN("abc")', 3], ['=UPPER("ab")', 'AB'], ['=PROPER("john o\'neil")', "John O'Neil"], ['=TRIM("  a   b ")', 'a b'], ['=SUBSTITUTE("aXbXc","X","-",2)', 'aXb-c'], ['=FIND("b","abc")', 2], ['=SEARCH("B","abc")', 2], ['=TEXTJOIN(",",TRUE,A2:A4,"")', 'a,b,a'],
    ['=DATE(2026,2,30)', 46083], ['=YEAR(46083)', 2026], ['=MONTH(46083)', 3], ['=DAY(46083)', 2], ['=EOMONTH(DATE(2024,1,31),1)', 45351], ['=WEEKDAY(DATE(2026,1,1))', 5], ['=EDATE(DATE(2026,1,31),1)', 46081],
    ["='Other sheet'!A1+2", 42], ['=ROW(A3)', 3], ['=COLUMN()', 5], ['=ROWS(A2:B5)', 4],
    ['=NOPE(1)', '#NAME?'], ['=1+', '#ERROR!'], ['=Z99', '#REF!'], ['="A1 stays"', 'A1 stays'], ['=A2:A5', '#VALUE!'], ['="x"+1', '#VALUE!'],
]) {
    test(`${formula} is ${JSON.stringify(expected)}`, () => assert.deepEqual(calculate(formula, data), expected));
}

test('an edit recalculates only what depends on it, in order', () => {
    const { engine, value } = open([[1, '=A1*2', '=B1+1', '=SUM(A1:C1)'], [5, '=A2*2', null, null]]);
    engine.recalculate();
    assert.deepEqual([value(1, 2), value(1, 3), value(1, 4)], [2, 3, 6]);

    engine.write([{ key: 's1/r1/c1', value: { v: 10 } }]);
    const changed = engine.recalculate();

    assert.deepEqual(changed.map(([, row, column]) => `${row}${column}`), ['r1c2', 'r1c3', 'r1c4']);
    assert.equal(value(1, 4), 51);
});

test('a cycle is an error for its cells and what depends on them, and ends when broken', () => {
    const { engine, value } = open([['=B1', '=A1', '=A1+1', 1]]);
    engine.recalculate();
    assert.deepEqual([value(1, 1), value(1, 2), value(1, 3)], ['#CYCLE!', '#CYCLE!', '#CYCLE!']);

    engine.write([{ key: 's1/r1/c2', value: { v: 4 } }]);
    engine.recalculate();
    assert.deepEqual([value(1, 1), value(1, 3)], [4, 5]);
});

test('a formula waits for rows that are not loaded and finishes when they arrive', () => {
    const { engine, asked, wire, value } = open([['=SUM(A2:A4)'], [1], [2], [3]], { viewed: false });
    engine.model.sheet('s1').remember({ r2: 1, r3: 2, r4: 3 });
    engine.place('s1', 0, wire.slice(0, 1), true);

    assert.deepEqual(engine.recalculate(), []);
    assert.deepEqual(asked.rows, [['s1', 1, 3]]);
    engine.place('s1', 1, wire.slice(1), false);
    engine.recalculate();
    assert.equal(value(1, 1), 6);
});

test('formulas in rows loaded only as input keep their stored results', () => {
    const { engine, wire, value, asked } = open([['=A2+1'], ['=A3+1'], ['=A4+1'], [1]], { viewed: false });
    engine.model.sheet('s1').remember({ r2: 1, r3: 2, r4: 3 });
    engine.place('s1', 0, wire.slice(0, 1), true);
    engine.recalculate();
    const second = { ...wire[1][1].c1, v: 99 };
    engine.place('s1', 1, [['r2', { c1: second }]], false);
    engine.recalculate();

    assert.equal(value(1, 1), 100);
    assert.equal(asked.rows.length, 1);
});

test('a total over a range too large to load is asked for', () => {
    const engine = new Engine([{ id: 's1', name: 'Main', rowCount: 1000000, columns: [{ id: 'c1' }, { id: 'c2' }] }], { need: assert.fail, total: request => asked.push(request) });
    const asked = [];
    engine.place('s1', 0, [['r1', { c2: { f: '=SUM({c1.*}:{c1.*})/2' } }], ['r2', { c2: { f: '=MEDIAN({c1.*}:{c1.*})' } }]], true);
    engine.recalculate();
    const cell = row => engine.model.sheet('s1').rows.get(row).cells.get('c2');
    assert.equal(cell('r2').e, '#LIMIT!');

    engine.setTotal(asked[0].key, { sum: 10, count: 4, min: 1, max: 4 });
    engine.recalculate();
    assert.equal(cell('r1').v, 5);
});

test('a formula that is typed again is calculated again', () => {
    const { engine, stored, value } = open([[2, '=A1*2']]);
    engine.recalculate();
    engine.write([{ key: 's1/r1/c2', value: { v: null, f: stored('=A1*2') } }]);

    assert.equal(engine.recalculate().length, 1);
    assert.equal(value(1, 2), 4);
});

test('a long chain does not run out of stack', () => {
    const rows = [[1], ...Array.from({ length: 20000 }, (_, i) => [`=A${i + 1}+1`])];
    const { engine, value } = open(rows);
    engine.recalculate();
    assert.equal(value(20001, 1), 20001);
});

test('references follow rows and columns that move', () => {
    const model = new WorkbookModel(info(5));
    const sheet = model.sheet('s1');
    sheet.place(0, [1, 2, 3, 4, 5].map(i => ({ id: `r${i}`, cells: {} })));
    const formula = toStored("=SUM(B2:$B$4)+'Other sheet'!A9&\"B2\"+A:B", model, sheet);
    assert.equal(formula, '=SUM({c2.r2}:{$c2.$r4})+#REF!&"B2"+{c1.*}:{c2.*}');

    sheet.insertRows({ after: 'r1', rows: ['n1'] });
    sheet.insertColumns({ columns: ['n2'] });
    assert.equal(toShown('=SUM({c2.r2}:{$c2.$r4})+{c1.*}:{c2.*}', model, sheet), '=SUM(C3:$C$5)+B:C');
    sheet.deleteRows({ rows: ['r2'] });
    assert.equal(toShown('={c2.r2}', model, sheet), '=#REF!');
});

test('copying a formula moves its relative references', () => {
    const model = new WorkbookModel(info(5));
    const sheet = model.sheet('s1');
    sheet.place(0, [1, 2, 3, 4, 5].map(i => ({ id: `r${i}`, cells: {} })));

    assert.equal(shift('={c1.r1}+{$c1.$r1}+{c1.*}', 2, 1, model, sheet), '={c2.r3}+{$c1.$r1}+{c2.*}');
    assert.equal(shift('={c1.r1}', -1, 0, model, sheet), '=#REF!');
});

test('a range outlives the rows and columns at its ends', () => {
    const model = new WorkbookModel(info(5));
    const sheet = model.sheet('s1');
    sheet.place(0, [1, 2, 3, 4, 5].map(i => ({ id: `r${i}`, cells: {} })));

    assert.equal(shrinkRanges('=SUM({c1.r1}:{c2.r5})', sheet, new Set(['r5', 'r4']), new Set(['c1']), true), '=SUM({c2.r1}:{c2.r3})');
    assert.equal(shrinkRanges('=SUM({c1.r1}:{c1.r2})', sheet, new Set(['r1', 'r2']), new Set(), true), '=SUM({c1.r1}:{c1.r2})');
});
