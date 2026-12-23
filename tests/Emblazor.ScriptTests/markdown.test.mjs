import assert from 'node:assert/strict';
import { test } from 'node:test';
import { BlockModel, divide, Draft, MAX_TEXT, newBlock } from '../../src/Emblazor/wwwroot/core/text/block-model.js';
import { fromMarkdown, toMarkdown } from '../../src/Emblazor/wwwroot/core/text/markdown.js';
import { format, join, splice, textOf } from '../../src/Emblazor/wwwroot/core/text/runs.js';
import { isImage, isLink, toLink } from '../../src/Emblazor/wwwroot/core/text/url.js';

const read = source => fromMarkdown(source).map(({ id, ...block }) => block);
const text = (value, marks = {}) => [{ text: value, ...marks }];

test('headings, paragraphs and rules', () => {
    assert.deepEqual(read('# One\n\nTwo\nlines\n\nThree  \nbroken\n\nUnder\n===\n\n---'), [
        { kind: 'heading', level: 1, text: text('One') },
        { kind: 'paragraph', text: text('Two lines') },
        { kind: 'paragraph', text: text('Three\nbroken') },
        { kind: 'heading', level: 1, text: text('Under') },
        { kind: 'divider' },
    ]);
});

test('lists keep their nesting, kind and ticks', () => {
    assert.deepEqual(read('- a\n  - b\n    1. c\n- d\n\n1. e\n\n- [x] f\n- [ ] g').map(b => [b.list, b.level ?? 0, b.checked ?? false, textOf(b.text)]), [
        ['bullet', 0, false, 'a'], ['bullet', 1, false, 'b'], ['numbered', 2, false, 'c'], ['bullet', 0, false, 'd'],
        ['numbered', 0, false, 'e'], ['check', 0, true, 'f'], ['check', 0, false, 'g'],
    ]);
});

test('inline formats nest and unmatched markers stay text', () => {
    assert.deepEqual(read('a **b *c* d** `x*y` ~~e~~ snake_case 2 * 3 * 4')[0].text, [
        { text: 'a ' }, { text: 'b ', bold: true }, { text: 'c', italic: true, bold: true }, { text: ' d', bold: true }, { text: ' ' },
        { text: 'x*y', code: true }, { text: ' ' }, { text: 'e', strike: true }, { text: ' snake_case 2 * 3 * 4' },
    ]);
});

test('links follow the allow-list', () => {
    assert.deepEqual(read('[ok](https://a.example/x_(y)) [bad](javascript:alert(1)) <https://b.example> [ref][r]\n\n[r]: /local')[0].text, [
        { text: 'ok', link: 'https://a.example/x_(y)' }, { text: ' bad ' }, { text: 'https://b.example', link: 'https://b.example' },
        { text: ' ' }, { text: 'ref', link: '/local' },
    ]);
});

test('tables, code and images', () => {
    assert.deepEqual(read('| a | b |\n|---|:-:|\n| 1 \\| 2 | **x** |\n\n```js\nlet a;\n\n# not\n```\n\n![Alt](/i.png)'), [
        { kind: 'table', table: { header: true, rows: [[text('a'), text('b')], [text('1 | 2'), text('x', { bold: true })]] } },
        { kind: 'code', text: text('let a;\n\n# not') },
        { kind: 'image', image: { source: '/i.png', alt: 'Alt' } },
    ]);
});

test('HTML in Markdown stays text', () => {
    assert.deepEqual(read('<script>alert(1)</script>'), [{ kind: 'paragraph', text: text('<script>alert(1)</script>') }]);
});

test('what Markdown can hold survives the round trip', () => {
    const source = [
        { kind: 'heading', level: 2, text: text('Plan #1') },
        { kind: 'paragraph', text: [{ text: 'A ' }, { text: 'bold ', bold: true }, { text: 'and ' }, { text: 'both', bold: true, italic: true }, { text: ' *literal* [x] \\ end' }] },
        { kind: 'paragraph', text: text('1. not a list\nsecond line\n# not a heading') },
        { kind: 'listItem', list: 'bullet', text: text('one') },
        { kind: 'listItem', list: 'bullet', level: 1, text: text('- two') },
        { kind: 'listItem', list: 'numbered', text: text('three') },
        { kind: 'listItem', list: 'check', checked: true, text: text('four') },
        { kind: 'quote', text: text('said\nso') },
        { kind: 'quote', text: text('again') },
        { kind: 'code', text: text('a ``` b\n  c') },
        { kind: 'divider' },
        { kind: 'image', image: { source: '/a(1.png', alt: 'An [image]' } },
        { kind: 'table', table: { header: true, rows: [[text('a|b'), []], [text('c'), [{ text: 'x`y', code: true }]]] } },
        { kind: 'paragraph', text: [{ text: 'See ' }, { text: 'this', link: 'https://a.example/?q=(x' }] },
    ];
    const again = read(toMarkdown(source.map((block, i) => ({ id: `b${i}`, ...block }))));
    source.at(1).text = [{ text: 'A ' }, { text: 'bold', bold: true }, { text: ' and ' }, { text: 'both', bold: true, italic: true }, { text: ' *literal* [x] \\ end' }];
    assert.deepEqual(again, source);
});

test('hostile addresses are refused', () => {
    for (const url of ['javascript:alert(1)', ' javascript:alert(1)', 'java\nscript:alert(1)', 'JaVaScRiPt:x', 'data:text/html,x', 'vbscript:x', '\u0001javascript:x', '']) {
        assert.equal(isLink(url), false, url);
        assert.equal(toLink(url) === null || isLink(toLink(url)), true);
    }
    assert.ok(isLink('/a:b') && isLink('?a=b:c') && isLink('MAILTO:a@b.c') && !isImage('mailto:a@b.c'));
    assert.equal(toLink('example.com/a'), 'https://example.com/a');
    assert.equal(toLink('me@example.com'), 'mailto:me@example.com');
});

test('runs join when their formats match', () => {
    assert.deepEqual(format([{ text: 'abcd' }], 1, 3, { bold: true }), [{ text: 'a' }, { text: 'bc', bold: true }, { text: 'd' }]);
    assert.deepEqual(format([{ text: 'a' }, { text: 'bc', bold: true }, { text: 'd' }], 0, 4, { bold: undefined }), [{ text: 'abcd' }]);
    assert.deepEqual(splice([{ text: 'abcd' }], 1, 3, [{ text: 'X' }]), [{ text: 'aXd' }]);
    assert.deepEqual(join([{ text: '' }]), []);
});

test('a draft names each change once and undoes to what was there', () => {
    const before = ['a', 'b', 'c'].map(id => ({ id, kind: 'paragraph', text: text(id) }));
    const model = new BlockModel(before);
    const draft = new Draft(model);
    draft.set({ ...draft.get('a'), text: text('a1') });
    draft.set({ ...draft.get('a'), text: text('a2') });
    draft.insertAfter('a', { id: 'n', kind: 'paragraph', text: text('n') });
    draft.insertAfter('n', { id: 'm', kind: 'paragraph' });
    draft.remove('n');
    draft.remove('b');
    assert.deepEqual(draft.operations.map(op => `${op.op} ${op.id ?? op.block.id} ${op.after ?? ''}`), ['setBlock a ', 'insertBlock m a', 'removeBlock b ']);
    assert.deepEqual(draft.touched, ['a', 'b']);

    const inverse = [];
    for (const op of draft.operations) {
        inverse.unshift(...op.op === 'setBlock' ? [{ op: 'setBlock', block: model.get(op.block.id) }] : model.invert(op));
        model.apply(op);
    }
    assert.deepEqual(model.blocks.map(block => block.id), ['a', 'm', 'c']);
    inverse.forEach(op => model.apply(op));
    assert.deepEqual(model.blocks, before);
});

test('formats, marks and signs that touch read back as they were written', () => {
    const paragraph = runs => ({ kind: 'paragraph', text: runs });
    for (const block of [
        paragraph([{ text: 'a', bold: true }, { text: 'b', italic: true }]),
        paragraph([{ text: 'a', italic: true }, { text: 'b', bold: true }, { text: 'c' }]),
        paragraph([{ text: 'a', bold: true }, { text: 'b', bold: true, italic: true }]),
        paragraph([{ text: 'a', code: true }, { text: 'b', strike: true }]),
        paragraph([{ text: 'Look!' }, { text: 'here', link: 'https://example.com' }]),
        paragraph([{ text: 'a\\', bold: true }, { text: 'b' }]),
        { kind: 'heading', level: 2, text: text('Learn C #') },
    ]) {
        assert.deepEqual(read(toMarkdown([{ id: 'x', ...block }])), [block]);
    }
    assert.deepEqual(read(toMarkdown([{ id: 'x', kind: 'paragraph', text: text('    four spaces') }])), [paragraph(text('four spaces'))]);
});

test('a long line of signs with nothing to close them is read in reasonable time', () => {
    const line = '5 * 3 *a '.repeat(20000);
    const started = performance.now();
    assert.equal(textOf(read(line)[0].text).length, line.length - 1);
    assert.ok(performance.now() - started < 5000);
});

test('a block from outside that is too long to save is broken between lines or words', () => {
    const lines = Array.from({ length: 5000 }, (_, i) => `line ${i}`);
    const parts = divide(newBlock('code', { text: text(lines.join('\n')) }));
    assert.ok(parts.length > 1 && parts.every(part => textOf(part.text).length <= MAX_TEXT));
    assert.equal(parts.map(part => textOf(part.text)).join('\n'), lines.join('\n'));

    const unbroken = `a${'😀'.repeat(MAX_TEXT)}`;
    const pieces = divide(newBlock('paragraph', { text: text(unbroken) })).map(part => textOf(part.text));
    assert.equal(pieces.join(''), unbroken);
    assert.ok(pieces.every(piece => piece.isWellFormed()));
    assert.equal(divide(newBlock('table', { table: { rows: [[text('x'.repeat(MAX_TEXT + 1))]] } })), null);
});

test('backslashes, pipes and line breaks in a table cell or around marks read back as they were written', () => {
    const cells = [text('a\\|b'), text('ends\\'), [{ text: 'c\\|d', code: true }], [{ text: 'e\\', code: true }]];
    const table = { kind: 'table', table: { header: true, rows: [cells] } };
    assert.deepEqual(read(toMarkdown([{ id: 'x', ...table }])), [table]);
    const broken = { kind: 'paragraph', text: [{ text: 'a' }, { text: '\n', bold: true }, { text: 'b\\\n' }, { text: 'c', italic: true }] };
    assert.equal(toMarkdown([{ id: 'x', ...broken }]), 'a\\\nb\\\\\\\n*c*\n');
});
