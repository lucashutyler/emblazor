import assert from 'node:assert/strict';
import { test } from 'node:test';
import { boundsOf, outline, resize, rotationTowards, snap, tidyBox } from '../../src/KindlingUI/wwwroot/components/presentation/geometry.js';
import { cleanElements, cleanSlides, DeckModel } from '../../src/KindlingUI/wwwroot/components/presentation/model.js';

const box = { x: 100, y: 100, width: 200, height: 100, rotation: 0 };
const near = (actual, expected) => Object.entries(expected).forEach(([name, value]) => assert.ok(Math.abs(actual[name] - value) < 0.01, `${name}: ${actual[name]} is not ${value}`));

test('resizing keeps the opposite corner in place', () => {
    near(resize(box, 'se', 50, 20), { x: 100, y: 100, width: 250, height: 120 });
    near(resize(box, 'nw', 50, 20), { x: 150, y: 120, width: 150, height: 80 });
    near(resize(box, 'e', 50, 20), { x: 100, y: 100, width: 250, height: 100 });
    near(resize(box, 'se', 100, 0, { keepRatio: true }), { width: 300, height: 150 });
    assert.ok(resize(box, 'e', -900, 0).width > 0);
});

test('a turned box resizes along its own sides', () => {
    const turned = { ...box, rotation: 90 };
    const before = boundsOf(turned);
    const after = resize(turned, 'e', 0, 50);
    near(after, { width: 250, height: 100 });
    near(boundsOf(after), { x: before.x, y: before.y, height: 250 });
});

test('rotation points the top towards the pointer', () => {
    assert.equal(rotationTowards(box, 200, 0), 0);
    assert.equal(rotationTowards(box, 400, 150), 90);
    assert.equal(rotationTowards(box, 200, 400), 180);
    assert.equal(rotationTowards(box, 0, 150), 270);
    assert.equal(rotationTowards(box, 290, 50, { steps: true }) % 15, 0);
});

test('a moving box is pulled onto the nearest lines', () => {
    const { dx, dy, guides } = snap({ x: 376, y: 303, width: 200, height: 100 }, [{ x: 0, y: 200, width: 50, height: 100 }]);
    assert.deepEqual([dx, dy, guides], [4, -3, [{ x: 480 }, { y: 300 }]]);
    assert.deepEqual(snap({ x: 300, y: 150, width: 33, height: 17 }, []).guides, []);
});

test('boxes are brought into what the server accepts', () => {
    assert.deepEqual(tidyBox({ x: '1.2345', y: NaN, width: -5, height: 1e9, rotation: -90 }), { x: 1.23, y: 0, width: 1, height: 5000, rotation: 270 });
    assert.match(outline('ellipse', { width: 100, height: 50 }, 2), /^M1 25A49 24 /);
});

const deck = () => new DeckModel([
    { id: 's1', elements: [{ id: 'a', kind: 'text', box }, { id: 'b', kind: 'shape', box, style: { fill: '#ffffff' } }] },
    { id: 's2', notes: 'n', elements: [] },
]);

test('every structural operation undoes to what was there', () => {
    for (const op of [
        { op: 'insertSlide', after: 's1', at: 1, slide: { id: 's3', elements: [] } },
        { op: 'removeSlide', slide: 's1' },
        { op: 'moveSlide', slide: 's2', after: null, at: 0 },
        { op: 'insertElement', slide: 's1', after: 'a', at: 1, element: { id: 'c', kind: 'text', box } },
        { op: 'removeElement', slide: 's1', element: 'a' },
        { op: 'moveElement', slide: 's1', element: 'a', after: 'b', at: 1 },
    ]) {
        const model = deck();
        const inverse = model.invert(op);
        model.apply(op);
        assert.notDeepEqual(model.slides, deck().slides, op.op);
        inverse.forEach(each => model.apply(each));
        assert.deepEqual(model.slides, deck().slides, op.op);
    }
});

test('each property is a unit of its own', () => {
    const model = deck();
    const units = model.explode({ op: 'setElement', slide: 's1', element: 'b', box: { ...box, x: 5 }, style: {} });
    assert.deepEqual(units.map(unit => unit.key), ['s1/b/box', 's1/b/style']);
    units.forEach(({ key, value }) => model.write(key, value));
    assert.equal(model.element('s1', 'b').box.x, 5);
    model.write('s2//notes', '');
    assert.equal(model.read('s2//notes'), '');
    assert.equal(model.read('gone//notes'), undefined);
});

test('waiting changes to one element are sent as one', () => {
    const waiting = [{ op: 'setElement', slide: 's1', element: 'a', box }];
    assert.equal(DeckModel.merge(waiting, { op: 'setElement', slide: 's1', element: 'a', style: {} }), true);
    assert.deepEqual(waiting, [{ op: 'setElement', slide: 's1', element: 'a', box, style: {} }]);
    assert.equal(DeckModel.merge(waiting, { op: 'setElement', slide: 's1', element: 'b', style: {} }), false);
});

test('what the clipboard holds is cleaned', () => {
    const [text, image, ...rest] = cleanElements([
        { id: '../x', kind: 'text', box: { x: 1, y: 2, width: 3, height: 4 }, style: { color: 'url(//evil)', fill: '#AABBCC', shape: 'star', size: 1 }, text: [{ kind: 'paragraph', html: '<b>', text: [{ text: 'a', link: 'javascript:1', bold: 1 }] }, { kind: 'image' }], onclick: 'x' },
        { kind: 'image', box, image: { source: '/a.png', alt: 5 } },
        { kind: 'image', box, image: { source: 'javascript:1' } },
        { kind: 'script', box }, null, 7, { kind: 'text' },
    ]);
    assert.deepEqual(rest, []);
    assert.deepEqual([text.style, text.text[0].text, text.text.length, Object.keys(text)], [{ fill: '#AABBCC' }, [{ text: 'a' }], 1, ['id', 'kind', 'box', 'style', 'text']]);
    assert.match(text.id, /^\w+$/);
    assert.deepEqual(image.image, { source: '/a.png' });
    assert.deepEqual(cleanSlides('x'), []);
});
