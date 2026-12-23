import { randomId } from '../live-document.js';
import { divide, Draft, isText, MAX_INDENT, MAX_TEXT, newBlock, sizeOf } from './block-model.js';
import { flatten, fromHtml, plainText, toHtml } from './html.js';
import { fromMarkdown, looksLikeMarkdown } from './markdown.js';
import { numberLists, readText, renderBlock } from './render.js';
import { format, formatAt, join, lengthOf, MARKS, plain, slice, splice, textOf } from './runs.js';

const SHORTCUTS = [
    [/^(#{1,3})$/, match => ({ kind: 'heading', level: match[1].length })],
    [/^[-*]$/, () => ({ kind: 'listItem', list: 'bullet' })],
    [/^1[.)]$/, () => ({ kind: 'listItem', list: 'numbered' })],
    [/^\[ ?\]$/, () => ({ kind: 'listItem', list: 'check' })],
    [/^>$/, () => ({ kind: 'quote' })],
];

class TooLong extends Error {}

/**
 * Text being edited in the page. The browser provides the caret, the selection and input methods; every change is made
 * to the model first and drawn from it, so what the browser would have done to the markup never matters.
 *
 * A place in the text is `{ id, cell, offset }`: a block, the row and column within a table or null, and how far in.
 *
 * The host decides what becomes of a change:
 * - `commit(operations, { join })` makes it and returns whether it was made. `join` names edits that undo together.
 * - `reserve(ids)` returns null when these blocks can be changed at once, or a promise of whether they can.
 * - `moved()` is told when the selection changed, `tell(message)` shows a message.
 * - `files(files)` takes dropped and pasted files, and returns whether it did. `taken(id)` names who has a block.
 * - `accepts(block)` is asked about blocks from outside, where not every kind has a place.
 */
export class TextSurface {
    #elements = new Map();
    #abort = new AbortController();
    #waiting = null;
    #composing = null;
    #marks = null;
    #dragged = null;
    #plainPaste = false;
    #tabLeaves = false;

    constructor(element, { model, classes, text, host }) {
        this.element = element;
        this.model = model;
        this.classes = classes;
        this.text = text;
        this.host = host;
        this.range = null;
        this.#listen();
        this.sync();
    }

    dispose() {
        this.#abort.abort();
    }

    get editable() {
        return this.element.isContentEditable;
    }

    set editable(on) {
        this.element.contentEditable = String(on);
        // aria-readonly needs the role it qualifies, and a textbox would flatten a document that's only for reading.
        for (const [name, value] of [['role', 'textbox'], ['aria-multiline', 'true'], ['aria-readonly', 'false']]) {
            if (on) {
                this.element.setAttribute(name, value);
            } else {
                this.element.removeAttribute(name);
            }
        }
    }

    // ── Drawing ──

    elementOf(id) {
        return this.#elements.get(id)?.element ?? null;
    }

    /** Draws what differs from the model. With an id, only that block is looked at. */
    sync(only = null) {
        if (only !== null) {
            this.#draw(this.model.get(only));
            this.#afterDraw();
            return;
        }
        const { blocks } = this.model;
        let next = this.element.firstElementChild;
        let structural = false;
        for (const block of blocks) {
            const isNext = next !== null && next === this.elementOf(block.id);
            const element = this.#draw(block);
            if (isNext) {
                next = element;
            }
            if (element === next) {
                next = next.nextElementSibling;
            } else {
                this.element.insertBefore(element, next);
                structural = true;
            }
        }
        while (next) {
            const gone = next;
            next = next.nextElementSibling;
            gone.remove();
            structural = true;
        }
        if (structural) {
            for (const id of [...this.#elements.keys()]) {
                if (!this.model.get(id)) {
                    this.#elements.delete(id);
                }
            }
        }
        this.#afterDraw();
    }

    #draw(block) {
        const drawn = this.#elements.get(block.id);
        // An input method loses its place when the text under it is replaced.
        if (drawn?.block === block || (drawn && this.#composing?.id === block.id)) {
            return drawn.element;
        }
        const element = renderBlock(block, this.classes, { label: this.text.done });
        drawn?.element.replaceWith(element);
        this.#elements.set(block.id, { block, element });
        this.#markTaken(block.id, element);
        this.relist = true;
        return element;
    }

    #afterDraw() {
        if (this.relist) {
            this.relist = false;
            numberLists(this.model.blocks, this.element.children);
        }
        // Setting the selection would end what an input method is writing.
        if (this.range && this.hasFocus && !this.#composing) {
            this.select(this.range);
        }
    }

    /** Marks the blocks other people have, and gives back the ones they are done with. */
    drawTaken() {
        for (const [id, { element }] of this.#elements) {
            this.#markTaken(id, element);
        }
    }

    #markTaken(id, element) {
        const by = this.host.taken(id);
        if (by === (element.dataset.taken ?? null)) {
            return;
        }
        const block = this.model.get(id);
        if (!block) {
            return;
        }
        if (by === null) {
            delete element.dataset.taken;
            element.removeAttribute('title');
            if (isText(block) || block.kind === 'table') {
                element.removeAttribute('contenteditable');
            }
        } else {
            element.dataset.taken = by;
            element.title = this.text.takenBy.replace('{0}', by);
            element.contentEditable = 'false';
        }
    }

    // ── Selection ──

    get hasFocus() {
        return document.activeElement === this.element;
    }

    focus() {
        this.#begin();
        this.element.focus({ preventScroll: true });
        this.select(this.range ?? this.startPoint());
    }

    /** A document can be empty, and then there's no place for a caret until it gets a paragraph. */
    #begin() {
        if (!this.editable || this.#waiting || this.model.blocks.length > 0) {
            return;
        }
        const block = newBlock();
        if (this.host.commit([{ op: 'insertBlock', after: null, at: 0, block }], {})) {
            this.sync();
            this.select(at(block.id, 0));
        }
    }

    startPoint() {
        const block = this.model.blocks[0];
        return block ? at(block.id, 0) : null;
    }

    select(range) {
        if (!range) {
            return;
        }
        this.range = this.#clamp(range.anchor ? range : { anchor: range, focus: range });
        const anchor = this.range && this.#toDom(this.range.anchor);
        const focus = this.range && this.#toDom(this.range.focus);
        if (!anchor || !focus) {
            return;
        }
        const selection = getSelection();
        if (selection.anchorNode !== anchor[0] || selection.anchorOffset !== anchor[1] || selection.focusNode !== focus[0] || selection.focusOffset !== focus[1]) {
            selection.setBaseAndExtent(...anchor, ...focus);
        }
        this.#moved();
    }

    scrollToCaret() {
        this.elementOf(this.range?.focus.id)?.scrollIntoView({ block: 'nearest' });
    }

    #moved() {
        const { start, end } = this.sorted();
        for (const element of this.element.querySelectorAll(':scope > [data-selected]')) {
            element.removeAttribute('data-selected');
        }
        for (const block of this.#between(start, end)) {
            if (!isText(block) && !start.cell && !end.cell && this.#covers(block, start, end)) {
                this.elementOf(block.id)?.setAttribute('data-selected', '');
            }
        }
        this.host.moved();
    }

    #clamp({ anchor, focus }) {
        const fix = point => {
            const block = this.model.get(point?.id);
            if (!block) {
                return null;
            }
            const runs = this.#runsAt(block, point.cell);
            return { id: point.id, cell: runs && point.cell ? point.cell : null, offset: Math.min(point.offset, runs ? lengthOf(runs) : 1) };
        };
        const ends = [fix(anchor), fix(focus)];
        const first = this.startPoint();
        return first && { anchor: ends[0] ?? ends[1] ?? first, focus: ends[1] ?? ends[0] ?? first };
    }

    /** The text of a block, or of one cell of it, or null where there is none. */
    #runsAt(block, cell) {
        return isText(block) ? block.text ?? [] : cell ? block.table?.rows[cell[0]]?.[cell[1]] ?? null : null;
    }

    sorted(range = this.range) {
        const { anchor, focus } = range;
        return compare(this.model, anchor, focus) <= 0 ? { start: anchor, end: focus } : { start: focus, end: anchor };
    }

    get isCollapsed() {
        return !this.range || compare(this.model, this.range.anchor, this.range.focus) === 0;
    }

    #holder(point) {
        const element = this.elementOf(point.id);
        if (!element) {
            return null;
        }
        return point.cell ? element.querySelector(`[data-e-cell="${point.cell.join(',')}"]`) : element.matches('[data-e-runs]') ? element : element.matches('table') ? null : element.querySelector('[data-e-runs]');
    }

    #toDom(point) {
        const holder = this.#holder(point);
        if (!holder) {
            const index = this.model.indexOf(point.id);
            return index < 0 ? null : [this.element, index + point.offset];
        }
        const walker = document.createTreeWalker(holder, NodeFilter.SHOW_TEXT);
        let left = point.offset;
        let last = null;
        while (walker.nextNode()) {
            last = walker.currentNode;
            if (left <= last.length) {
                return [last, left];
            }
            left -= last.length;
        }
        return last ? [last, last.length] : [holder, 0];
    }

    #fromDom(node, offset) {
        const element = node.nodeType === Node.TEXT_NODE ? node.parentElement : node;
        if (!this.element.contains(element)) {
            return null;
        }
        const holder = element.closest('[data-e-runs]');
        if (holder && this.element.contains(holder)) {
            const id = holder.closest('[data-e-block]').dataset.eBlock;
            if (!this.model.get(id)) {
                return null;
            }
            const before = document.createRange();
            before.setStart(holder, 0);
            before.setEnd(node, offset);
            return { id, cell: holder.dataset.eCell?.split(',').map(Number) ?? null, offset: before.toString().length };
        }
        const { blocks } = this.model;
        if (blocks.length === 0) {
            return null;
        }
        if (element === this.element) {
            const block = blocks[offset];
            return block ? at(block.id, 0) : at(blocks.at(-1).id, sizeOf(blocks.at(-1)));
        }
        const block = this.model.get(element.closest('[data-e-block]')?.dataset.eBlock);
        return block && at(block.id, offset === 0 ? 0 : sizeOf(block));
    }

    /** Takes the selection over from the page. Returns false when it isn't in here. */
    readSelection() {
        const selection = getSelection();
        if (!selection.anchorNode || this.#composing) {
            return false;
        }
        const anchor = this.#fromDom(selection.anchorNode, selection.anchorOffset);
        const focus = this.#fromDom(selection.focusNode, selection.focusOffset);
        if (!anchor || !focus) {
            return false;
        }
        const same = this.range && compare(this.model, anchor, this.range.anchor) === 0 && compare(this.model, focus, this.range.focus) === 0;
        this.range = { anchor, focus };
        if (!same) {
            this.#marks = null;
            this.#moved();
        }
        return true;
    }

    pointFrom(x, y) {
        const position = document.caretPositionFromPoint?.(x, y);
        const range = position ? null : document.caretRangeFromPoint?.(x, y);
        const point = position ? this.#fromDom(position.offsetNode, position.offset) : range ? this.#fromDom(range.startContainer, range.startOffset) : null;
        return point;
    }

    // ── Changing ──

    /**
     * Makes a change. `change(draft)` edits the draft and returns the selection to leave, or nothing to keep it. While
     * the answer to a check-out is awaited, changes made meanwhile line up behind it. Changes with the same `join` in
     * the same block undo together. The block is read here, as a change that waited can find the caret in another one.
     */
    run(change, options = {}) {
        if (this.#waiting) {
            this.#waiting.push([change, options]);
            return;
        }
        if (!this.editable || !this.range) {
            return;
        }
        this.range = this.#clamp(this.range);
        const draft = new Draft(this.model);
        let next;
        try {
            next = change(draft);
            if (draft.length === 0) {
                next = at(draft.insertAfter(null, newBlock()).id, 0);
            }
        } catch (error) {
            if (!(error instanceof TooLong)) {
                throw error;
            }
            this.host.tell(this.text.textTooLong);
            return;
        }
        if (draft.operations.length === 0) {
            this.select(next);
            return;
        }
        const reserved = this.host.reserve(draft.touched);
        if (reserved) {
            this.#waiting = [];
            void reserved.then(granted => {
                const waiting = this.#waiting;
                this.#waiting = null;
                if (granted) {
                    this.run(change, options);
                }
                waiting.forEach(each => this.run(...each));
            });
            return;
        }
        if (!this.host.commit(draft.operations, options.join ? { join: `${options.join} ${this.range.focus.id}` } : {})) {
            return;
        }
        const marks = this.#marks;
        if (next) {
            this.range = next.anchor ? next : { anchor: next, focus: next };
        }
        const single = draft.operations.length === 1 && draft.operations[0].op === 'setBlock' ? draft.operations[0].block.id : null;
        this.sync(single);
        this.select(this.range);
        this.#marks = options.keepMarks ? marks : null;
        this.scrollToCaret();
    }

    #between(start, end, from = this.model) {
        const blocks = from.blocks;
        return blocks.slice(from.indexOf(start.id), from.indexOf(end.id) + 1);
    }

    #covers(block, start, end) {
        return (block.id !== start.id || (start.offset === 0 && !start.cell)) && (block.id !== end.id || (end.offset > 0 && !end.cell));
    }

    #set(draft, block, cell, runs) {
        if (lengthOf(runs) > MAX_TEXT) {
            throw new TooLong();
        }
        if (!cell) {
            draft.set({ ...block, text: runs });
            return;
        }
        const rows = block.table.rows.map((row, r) => r === cell[0] ? row.map((old, c) => c === cell[1] ? runs : old) : row);
        draft.set({ ...block, table: { ...block.table, rows } });
    }

    /** Takes the selected text out. Returns where it was. */
    #cut(draft, { start, end } = this.sorted()) {
        const first = draft.get(start.id);
        if (compare(this.model, start, end) === 0) {
            return start;
        }
        if (start.id === end.id && isSame(start.cell, end.cell)) {
            const runs = this.#runsAt(first, start.cell);
            if (runs) {
                this.#set(draft, first, start.cell, splice(runs, start.offset, end.offset));
                return start;
            }
            return this.#removeWhole(draft, first);
        }
        if (start.id === end.id) {
            this.#clearCells(draft, first, start.cell ?? [0, 0], end.cell ?? lastCell(first));
            return start;
        }
        // A selection that ends before the first character of a block, as a triple click makes, doesn't include it.
        const last = draft.get(end.id);
        const reachesLast = end.offset > 0 || end.cell !== null || (isText(first) && start.offset > 0);
        let caret = start;
        for (const block of this.#between(start, end).slice(1, -1)) {
            draft.remove(block.id);
        }
        let tail = [];
        if (isText(last)) {
            if (reachesLast) {
                tail = slice(last.text, end.offset);
                draft.remove(last.id);
            }
        } else if (end.cell) {
            this.#clearCells(draft, last, [0, 0], end.cell);
        } else if (end.offset > 0) {
            draft.remove(last.id);
        }
        if (isText(first)) {
            this.#set(draft, first, null, join(slice(first.text, 0, start.offset), tail));
        } else if (start.cell) {
            this.#clearCells(draft, first, start.cell, lastCell(first));
        } else if (start.offset === 0) {
            caret = isText(last) && draft.get(last.id) ? at(last.id, 0) : this.#removeWhole(draft, first, tail);
        } else if (tail.length > 0) {
            caret = at(draft.insertAfter(first.id, newBlock('paragraph', { text: tail })).id, 0);
        }
        return caret;
    }

    #clearCells(draft, block, from, to) {
        const rows = block.table.rows.map((row, r) => row.map((cell, c) => {
            const order = r * row.length + c;
            return order >= from[0] * row.length + from[1] && order <= to[0] * row.length + to[1] ? [] : cell;
        }));
        draft.set({ ...block, table: { ...block.table, rows } });
    }

    /** Puts an empty paragraph where an image, a table or a rule was. */
    #removeWhole(draft, block, text = []) {
        const { id } = draft.insertAfter(block.id, newBlock('paragraph', { text }));
        draft.remove(block.id);
        return at(id, 0);
    }

    type(text) {
        if (text === ' ' && this.isCollapsed && this.#expandShortcut()) {
            return;
        }
        this.run(draft => {
            const point = this.#cut(draft);
            const marks = this.#marks;
            return this.#insertRuns(draft, point, (runs, offset) => plain(text, marks ?? formatAt(runs, offset)));
        }, { join: 'type' });
    }

    #insertRuns(draft, point, create) {
        let block = draft.get(point.id);
        let { cell, offset } = point;
        let runs = this.#runsAt(block, cell);
        if (!runs) {
            block = draft.insertAfter(offset === 0 ? draft.at(draft.indexOf(block.id) - 1)?.id ?? null : block.id, newBlock());
            [cell, offset, runs] = [null, 0, []];
        }
        const inserted = create(runs, offset);
        this.#set(draft, block, cell, splice(runs, offset, offset, inserted));
        return { id: block.id, cell, offset: offset + lengthOf(inserted) };
    }

    // `# `, `- ` and the like at the start of a paragraph. It's a step of its own, so undo gives the characters back.
    #expandShortcut() {
        const { id, offset } = this.range.focus;
        const block = this.model.get(id);
        const typed = block.kind === 'paragraph' ? textOf(slice(block.text, 0, offset)) : '';
        const [match, values] = SHORTCUTS.map(([pattern, make]) => [pattern.exec(typed), make]).find(([found]) => found) ?? [];
        if (!match) {
            return false;
        }
        this.run(draft => {
            const current = draft.get(id);
            draft.set({ ...current, ...values(match), text: slice(current.text, offset) });
            return at(id, 0);
        });
        return true;
    }

    #split() {
        this.run(draft => {
            const point = this.#cut(draft);
            const block = draft.get(point.id);
            const { offset } = point;
            if (point.cell) {
                return this.#insertRuns(draft, point, () => plain('\n'));
            }
            if (!isText(block)) {
                return at(draft.insertAfter(offset === 0 ? draft.at(draft.indexOf(block.id) - 1)?.id ?? null : block.id, newBlock()).id, 0);
            }
            const length = lengthOf(block.text);
            if (block.kind === 'listItem' && length === 0) {
                draft.set(block.level > 0 ? { ...block, level: block.level - 1 } : { ...block, kind: 'paragraph' });
                return point;
            }
            if (block.kind === 'code') {
                if (offset < length || !textOf(block.text).endsWith('\n')) {
                    return this.#insertRuns(draft, point, () => plain('\n'));
                }
                draft.set({ ...block, text: slice(block.text, 0, length - 1) });
                return at(draft.insertAfter(block.id, newBlock()).id, 0);
            }
            const kind = block.kind === 'heading' && (offset === length || offset === 0) ? { kind: 'paragraph' } : { ...block, checked: false };
            const { id: _, text: __, ...values } = kind;
            if (offset === 0 && length > 0) {
                draft.insertAfter(draft.at(draft.indexOf(block.id) - 1)?.id ?? null, newBlock(values.kind, values));
                return point;
            }
            draft.set({ ...block, text: slice(block.text, 0, offset) });
            return at(draft.insertAfter(block.id, newBlock(values.kind, { ...values, text: slice(block.text, offset) })).id, 0);
        });
    }

    #delete(event) {
        const backward = /Backward$/.test(event.inputType);
        const target = event.getTargetRanges?.()[0];
        const wanted = target ? [this.#fromDom(target.startContainer, target.startOffset), this.#fromDom(target.endContainer, target.endOffset)] : [];
        const wholeCharacter = /^deleteContent/.test(event.inputType);
        this.run(draft => {
            if (!this.isCollapsed) {
                return this.#cut(draft);
            }
            const point = this.range.focus;
            const block = draft.get(point.id);
            const runs = this.#runsAt(block, point.cell);
            if (runs && (backward ? point.offset > 0 : point.offset < lengthOf(runs))) {
                const [from, to] = wanted;
                const usable = !wholeCharacter && from && to && from.id === point.id && to.id === point.id && isSame(from.cell, point.cell) && isSame(to.cell, point.cell) && from.offset < to.offset;
                const [start, end] = usable ? [from.offset, to.offset] : characterAt(textOf(runs), point.offset, backward);
                this.#set(draft, block, point.cell, splice(runs, start, end));
                return { ...point, offset: start };
            }
            if (point.cell) {
                return point;
            }
            if (!runs) {
                return this.#removeWhole(draft, block);
            }
            return backward ? this.#joinBackward(draft, block) : this.#joinForward(draft, block);
        }, { join: 'delete' });
    }

    #joinBackward(draft, block) {
        const start = at(block.id, 0);
        if (block.kind === 'listItem' && block.level > 0) {
            draft.set({ ...block, level: block.level - 1 });
            return start;
        }
        if (block.kind !== 'paragraph') {
            draft.set({ ...block, kind: 'paragraph' });
            return start;
        }
        const previous = draft.at(draft.indexOf(block.id) - 1);
        return previous ? this.#joinTwo(draft, previous, block) : start;
    }

    #joinForward(draft, block) {
        const next = draft.at(draft.indexOf(block.id) + 1);
        return next ? this.#joinTwo(draft, block, next) : at(block.id, sizeOf(block));
    }

    #joinTwo(draft, first, second) {
        if (!isText(first) || !isText(second)) {
            const other = isText(first) ? second : first;
            const caret = isText(first) ? at(first.id, sizeOf(first)) : at(second.id, 0);
            if (other.kind === 'divider') {
                draft.remove(other.id);
                return caret;
            }
            // The first press selects an image or a table; the next one removes it.
            return { anchor: at(other.id, 0), focus: at(other.id, 1) };
        }
        const offset = sizeOf(first);
        draft.remove(second.id);
        this.#set(draft, first, null, join(first.text ?? [], second.text ?? []));
        return at(first.id, offset);
    }

    // ── Formatting ──

    /** The selected part of each place that holds text, as `{ block, cell, from, to, runs }`. */
    #pieces(draft) {
        const { start, end } = this.sorted();
        const pieces = [];
        for (const block of this.#between(start, end, draft)) {
            const isFirst = block.id === start.id;
            const isLast = block.id === end.id;
            if (isText(block)) {
                pieces.push({ block, cell: null, from: isFirst ? start.offset : 0, to: isLast ? end.offset : sizeOf(block), runs: block.text ?? [] });
            } else if (block.kind === 'table') {
                block.table.rows.forEach((row, r) => row.forEach((runs, c) => {
                    const order = r * row.length + c;
                    const first = isFirst && start.cell ? start.cell[0] * row.length + start.cell[1] : 0;
                    const last = isLast && end.cell ? end.cell[0] * row.length + end.cell[1] : Infinity;
                    if (order >= first && order <= last) {
                        pieces.push({ block, cell: [r, c], from: isFirst && start.cell && order === first ? start.offset : 0, to: isLast && order === last ? end.offset : lengthOf(runs), runs });
                    }
                }));
            }
        }
        return pieces;
    }

    /** What the toolbar shows: the block's kind and the formats everything selected has. */
    get format() {
        const { start } = this.sorted();
        const block = this.model.get(start.id);
        const runs = this.#runsAt(block, start.cell) ?? [];
        if (this.isCollapsed) {
            return { block, marks: this.#marks ?? formatAt(runs, start.offset) };
        }
        const selected = this.#pieces(this.model).flatMap(piece => slice(piece.runs, piece.from, piece.to));
        const marks = Object.fromEntries([...MARKS, 'link'].map(mark => [mark, selected.length > 0 && selected.every(run => run[mark]) && selected[0][mark]]).filter(([, on]) => on));
        return { block, marks };
    }

    toggle(mark) {
        const { block, marks } = this.format;
        if (block.kind === 'code') {
            return;
        }
        if (this.isCollapsed) {
            const { link, ...rest } = marks;
            this.#marks = { ...rest, [mark]: marks[mark] ? undefined : true };
            this.host.moved();
            return;
        }
        this.#apply({ [mark]: marks[mark] ? undefined : true });
    }

    #apply(changes) {
        this.run(draft => {
            const tables = new Map();
            for (const { block, cell, from, to, runs } of this.#pieces(draft)) {
                const changed = format(runs, from, to, changes);
                if (cell) {
                    const rows = tables.get(block) ?? block.table.rows.map(row => [...row]);
                    rows[cell[0]][cell[1]] = changed;
                    tables.set(block, rows);
                } else if (block.kind !== 'code') {
                    this.#set(draft, block, null, changed);
                }
            }
            for (const [block, rows] of tables) {
                draft.set({ ...block, table: { ...block.table, rows } });
            }
            return this.range;
        });
    }

    /** Links what is selected, or the link around the caret, or puts the address in when there's neither. */
    link(url) {
        const { marks } = this.format;
        if (this.isCollapsed && marks.link) {
            this.#selectLink(marks.link);
        }
        if (!this.isCollapsed) {
            this.#apply({ link: url ?? undefined });
        } else if (url) {
            this.run(draft => this.#insertRuns(draft, this.range.focus, () => plain(url, { link: url })));
        }
    }

    #selectLink(link) {
        const { id, cell, offset } = this.range.focus;
        let start = 0;
        for (const run of this.#runsAt(this.model.get(id), cell)) {
            const end = start + run.text.length;
            if (run.link === link && offset > start && offset <= end) {
                this.range = { anchor: { id, cell, offset: start }, focus: { id, cell, offset: end } };
                return;
            }
            start = end;
        }
    }

    clearFormat() {
        this.#apply(Object.fromEntries([...MARKS, 'link'].map(mark => [mark, undefined])));
    }

    /** Turns the selected blocks into a kind, or changes something about them. */
    change(values) {
        this.run(draft => {
            const { start, end } = this.sorted();
            for (const block of this.#between(start, end, draft)) {
                const next = typeof values === 'function' ? values(block) : values;
                if (next && (isText(block) || next.kind === undefined)) {
                    draft.set({ ...block, ...next });
                }
            }
            return this.range;
        });
    }

    toggleList(list) {
        const { block } = this.format;
        const on = block.kind === 'listItem' && block.list === list;
        this.change(on ? { kind: 'paragraph' } : each => ({ kind: 'listItem', list, level: each.kind === 'listItem' ? each.level : undefined }));
    }

    indent(by) {
        this.change(block => block.kind === 'listItem' ? { level: Math.min(Math.max((block.level ?? 0) + by, 0), MAX_INDENT) } : null);
    }

    move(ids, by) {
        this.run(draft => {
            const first = draft.indexOf(ids[0]);
            const last = draft.indexOf(ids.at(-1));
            if (by < 0 ? first > 0 : last < draft.length - 1) {
                const neighbour = draft.at(by < 0 ? first - 1 : last + 1);
                draft.move(neighbour.id, by < 0 ? ids.at(-1) : draft.at(first - 1)?.id ?? null);
            }
            return this.range;
        });
    }

    get selectedIds() {
        const { start, end } = this.sorted();
        return this.#between(start, end).map(block => block.id);
    }

    // ── Inserting ──

    /** Puts blocks at the caret, the first joining the text before it and the last the text after. */
    insert(blocks) {
        const accepted = this.host.accepts ? blocks.filter(block => this.host.accepts(block)) : blocks;
        this.#begin();
        if (accepted.length > 0) {
            this.run(draft => {
                const parts = accepted.map(divide);
                if (parts.includes(null)) {
                    throw new TooLong();
                }
                return this.#insertBlocks(draft, this.#cut(draft), parts.flat());
            });
        }
    }

    #insertBlocks(draft, point, blocks) {
        const block = draft.get(point.id);
        if (point.cell || block.kind === 'code') {
            return this.#insertRuns(draft, point, () => block.kind === 'code' ? plain(textOf(flatten(blocks))) : flatten(blocks));
        }
        let [first, ...rest] = blocks;
        let last = block;
        let tail = [];
        if (isText(block)) {
            const head = slice(block.text, 0, point.offset);
            tail = slice(block.text, point.offset);
            if (isText(first) && (first.kind === 'paragraph' || head.length === 0)) {
                const merged = head.length === 0 && first.kind !== 'paragraph' ? { ...first, id: block.id } : block;
                this.#set(draft, merged, null, join(head, first.text ?? []));
            } else {
                rest = blocks;
                this.#set(draft, block, null, head);
            }
        } else {
            rest = blocks;
            last = point.offset === 0 ? draft.at(draft.indexOf(block.id) - 1) ?? null : block;
        }
        for (const each of rest) {
            last = draft.insertAfter(last?.id ?? null, { ...each, id: randomId() });
        }
        if (rest === blocks && isText(block) && !draft.get(block.id).text) {
            draft.remove(block.id);
        }
        last = draft.get(last.id);
        if (!isText(last)) {
            const next = draft.at(draft.indexOf(last.id) + 1);
            if (tail.length === 0 && next && isText(next)) {
                return at(next.id, 0);
            }
            return at(draft.insertAfter(last.id, newBlock('paragraph', { text: tail })).id, 0);
        }
        const offset = sizeOf(last);
        if (tail.length > 0) {
            this.#set(draft, last, null, join(last.text ?? [], tail));
        }
        return at(last.id, offset);
    }

    /** The selected blocks, cut to what is selected. */
    fragment() {
        const { start, end } = this.sorted();
        if (start.id === end.id && (start.cell || end.cell)) {
            const block = this.model.get(start.id);
            if (isSame(start.cell, end.cell)) {
                return [newBlock('paragraph', { text: slice(this.#runsAt(block, start.cell), start.offset, end.offset) })];
            }
            const [from, to] = [start.cell ?? [0, 0], end.cell ?? lastCell(block)];
            const [top, bottom] = [from[0], to[0]];
            const [left, right] = top === bottom ? [from[1], to[1]] : [0, Infinity];
            return [{ ...block, table: { rows: block.table.rows.slice(top, bottom + 1).map(row => row.slice(left, right + 1)), ...(top === 0 && block.table.header ? { header: true } : {}) } }];
        }
        return this.#between(start, end).flatMap(block => {
            if (!isText(block)) {
                return start.cell || end.cell || this.#covers(block, start, end) ? [block] : [];
            }
            const text = slice(block.text, block.id === start.id ? start.offset : 0, block.id === end.id ? end.offset : Infinity);
            return block.id === end.id && end.offset === 0 && start.id !== end.id ? [] : [{ ...block, text }];
        });
    }

    #onCopy(event, cut) {
        if (this.isCollapsed) {
            return;
        }
        event.preventDefault();
        this.#putFragment(event.clipboardData);
        if (cut && this.editable) {
            this.run(draft => this.#cut(draft));
        }
    }

    #putFragment(transfer) {
        const blocks = this.fragment();
        // Part of one paragraph is copied as text in a line, so pasting it doesn't start a new one.
        const isInline = blocks.length === 1 && isText(blocks[0]) && lengthOf(blocks[0].text) < sizeOf(this.model.get(blocks[0].id) ?? blocks[0]);
        transfer.setData('text/html', toHtml(isInline ? [{ ...blocks[0], kind: 'paragraph' }] : blocks, { base: location.href }));
        transfer.setData('text/plain', plainText(blocks));
    }

    #blocksFrom(transfer, literal) {
        const html = literal ? '' : transfer.getData('text/html');
        const text = transfer.getData('text/plain').replace(/\r\n?/g, '\n');
        const read = html ? fromHtml(html) : [];
        if (read.length > 0) {
            return read;
        }
        if (!literal && looksLikeMarkdown(text)) {
            return fromMarkdown(text);
        }
        return text ? text.replace(/\n$/, '').split(/\n/).map(line => newBlock('paragraph', { text: plain(line) })) : [];
    }

    #onPaste(event) {
        event.preventDefault();
        const literal = this.#plainPaste;
        this.#plainPaste = false;
        const files = [...event.clipboardData.files];
        // A copied picture from a page or an office program comes with markup; the markup wins when it says more.
        if (files.length > 0 && !event.clipboardData.getData('text/plain') && this.host.files?.(files)) {
            return;
        }
        this.insert(this.#blocksFrom(event.clipboardData, literal));
    }

    #onDrop(event) {
        const point = this.pointFrom(event.clientX, event.clientY);
        const dragged = this.#dragged;
        this.#dragged = null;
        if (!point || !this.editable) {
            return;
        }
        event.preventDefault();
        this.element.focus({ preventScroll: true });
        const files = [...event.dataTransfer.files];
        if (files.length > 0) {
            this.select(point);
            this.host.files?.(files);
            return;
        }
        if (!dragged) {
            const blocks = this.#blocksFrom(event.dataTransfer, false);
            this.select(point);
            this.insert(blocks);
            return;
        }
        this.range = dragged;
        const { start, end } = this.sorted();
        if (compare(this.model, point, start) >= 0 && compare(this.model, point, end) <= 0) {
            return;
        }
        const blocks = this.fragment();
        const copies = event.ctrlKey || event.altKey;
        this.run(draft => {
            if (copies) {
                return this.#insertBlocks(draft, point, blocks);
            }
            const gap = this.#cut(draft, { start, end });
            return this.#insertBlocks(draft, isSamePlace(point, end) ? { ...gap, offset: gap.offset + point.offset - end.offset } : point, blocks);
        });
    }

    // ── Events ──

    #listen() {
        const { signal } = this.#abort;
        const on = (target, type, handler) => target.addEventListener(type, handler, { signal });
        on(document, 'selectionchange', () => this.hasFocus && !this.#waiting && this.readSelection());
        on(this.element, 'beforeinput', event => this.#onInput(event));
        on(this.element, 'keydown', event => this.#onKey(event));
        on(this.element, 'compositionstart', () => this.#onComposing());
        on(this.element, 'compositionend', () => this.#onComposed());
        on(this.element, 'copy', event => this.#onCopy(event, false));
        on(this.element, 'cut', event => this.#onCopy(event, true));
        on(this.element, 'paste', event => this.#onPaste(event));
        on(this.element, 'dragstart', event => {
            this.readSelection();
            this.#dragged = this.range;
            this.#putFragment(event.dataTransfer);
            event.dataTransfer.effectAllowed = 'copyMove';
        });
        on(this.element, 'dragend', () => this.#dragged = null);
        on(this.element, 'dragover', event => this.editable && event.preventDefault());
        on(this.element, 'drop', event => this.#onDrop(event));
        on(this.element, 'mousedown', event => {
            const block = this.model.get(event.target.closest('[data-e-block]')?.dataset.eBlock);
            if (block && (block.kind === 'image' || block.kind === 'divider')) {
                event.preventDefault();
                this.element.focus({ preventScroll: true });
                this.select({ anchor: at(block.id, 0), focus: at(block.id, 1) });
            }
        });
        on(this.element, 'click', event => {
            const link = event.target.closest('a[href]');
            if (link && this.editable) {
                event.preventDefault();
                if (event.ctrlKey || event.metaKey) {
                    window.open(link.href, '_blank', 'noopener');
                }
            }
            if (event.target.matches('input[type="checkbox"]')) {
                event.preventDefault();
                this.#tick(event.target.closest('[data-e-block]').dataset.eBlock);
            }
        });
    }

    #tick(id) {
        if (!this.editable || this.host.taken(id) !== null) {
            return;
        }
        this.range ??= { anchor: at(id, 0), focus: at(id, 0) };
        const box = this.elementOf(id).querySelector('input');
        this.run(draft => {
            const block = draft.get(id);
            if (block) {
                draft.set({ ...block, checked: !block.checked });
            }
            return this.range;
        });
        // The browser puts a cancelled click's old state back after this handler, so the drawn state is set once more.
        setTimeout(() => {
            const drawn = this.elementOf(id)?.querySelector('input') ?? box;
            drawn.checked = this.model.get(id)?.checked === true;
        });
    }

    #onInput(event) {
        if (this.#composing || event.inputType === 'insertCompositionText') {
            return;
        }
        event.preventDefault();
        this.#begin();
        if (!this.#waiting) {
            this.readSelection();
        }
        if (!this.range) {
            return;
        }
        switch (event.inputType) {
            case 'insertText': this.type(event.data ?? ''); break;
            case 'insertReplacementText': this.#replace(event); break;
            case 'insertParagraph': this.#split(); break;
            case 'insertLineBreak': this.run(draft => this.#insertRuns(draft, this.#cut(draft), () => plain('\n'))); break;
            case 'historyUndo': this.host.undo?.(); break;
            case 'historyRedo': this.host.redo?.(); break;
            default:
                if (/^delete(Content|Word|SoftLine|HardLine|EntireSoftLine)/.test(event.inputType)) {
                    this.#delete(event);
                }
        }
    }

    // A spelling correction names the word it replaces.
    #replace(event) {
        const target = event.getTargetRanges()[0];
        const text = event.data ?? event.dataTransfer?.getData('text/plain') ?? '';
        const start = target && this.#fromDom(target.startContainer, target.startOffset);
        const end = target && this.#fromDom(target.endContainer, target.endOffset);
        if (start && end) {
            this.range = { anchor: start, focus: end };
        }
        this.run(draft => {
            const marks = formatAt(this.#runsAt(draft.get(this.sorted().start.id), this.sorted().start.cell) ?? [], this.sorted().start.offset + 1);
            return this.#insertRuns(draft, this.#cut(draft), () => plain(text, marks));
        });
    }

    #onComposing() {
        this.#begin();
        this.readSelection();
        if (!this.range) {
            return;
        }
        const { start, end } = this.sorted();
        // The browser would take several blocks apart itself, and this can't be stopped. Nothing is lost this way.
        if (!isSamePlace(start, end)) {
            this.select(end);
        }
        this.#composing = { id: end.id, cell: end.cell };
        void this.host.reserve([end.id]);
    }

    #onComposed() {
        const { id, cell } = this.#composing ?? {};
        this.#composing = null;
        const block = this.model.get(id);
        const holder = block && this.#holder({ id, cell });
        if (!holder || !this.readSelection()) {
            this.#elements.get(id) && (this.#elements.get(id).block = null);
            this.sync();
            return;
        }
        const runs = readText(holder);
        const { range } = this;
        this.#elements.get(id).block = null;
        this.run(draft => {
            const current = draft.get(id);
            if (current) {
                this.#set(draft, current, cell, runs);
            }
            return range;
        }, { join: 'type' });
        this.sync(id);
    }

    #onKey(event) {
        if (this.#composing || event.isComposing) {
            return;
        }
        const command = event.ctrlKey || event.metaKey;
        const key = event.key.toLowerCase();
        this.#plainPaste = command && event.shiftKey && key === 'v';
        const run = action => {
            event.preventDefault();
            this.readSelection();
            action();
        };
        if (command && key === 'z') {
            run(() => event.shiftKey ? this.host.redo?.() : this.host.undo?.());
        } else if (command && key === 'y') {
            run(() => this.host.redo?.());
        } else if (command && !event.altKey && { b: 'bold', i: 'italic', u: 'underline' }[key]) {
            run(() => this.toggle({ b: 'bold', i: 'italic', u: 'underline' }[key]));
        } else if (command && event.altKey && /^Digit[0-3]$/.test(event.code)) {
            const level = Number(event.code.at(-1));
            run(() => this.change(level ? { kind: 'heading', level } : { kind: 'paragraph' }));
        } else if (event.altKey && event.shiftKey && (key === 'arrowup' || key === 'arrowdown')) {
            run(() => this.move(this.selectedIds, key === 'arrowup' ? -1 : 1));
        } else if (key === 'tab' && !command && !event.altKey && !this.#tabLeaves && this.editable) {
            this.#onTab(event);
        }
        // Tab indents in a list, so there has to be another way out with the keyboard.
        this.#tabLeaves = key === 'escape' || (this.#tabLeaves && key === 'shift');
    }

    #onTab(event) {
        this.readSelection();
        const { block } = this.format;
        const { cell, id } = this.range.focus;
        if (block.kind === 'listItem') {
            event.preventDefault();
            this.indent(event.shiftKey ? -1 : 1);
        } else if (cell) {
            const columns = block.table.rows[0].length;
            const next = cell[0] * columns + cell[1] + (event.shiftKey ? -1 : 1);
            if (next < 0) {
                return;
            }
            event.preventDefault();
            const to = [Math.floor(next / columns), next % columns];
            if (to[0] < block.table.rows.length) {
                this.select({ anchor: { id, cell: to, offset: 0 }, focus: { id, cell: to, offset: lengthOf(block.table.rows[to[0]][to[1]]) } });
                return;
            }
            this.run(draft => {
                const current = draft.get(id);
                draft.set({ ...current, table: { ...current.table, rows: [...current.table.rows, current.table.rows[0].map(() => [])] } });
                return { id, cell: to, offset: 0 };
            });
        }
    }
}

export function at(id, offset) {
    return { id, cell: null, offset };
}

function lastCell({ table }) {
    return [table.rows.length - 1, table.rows[0].length - 1];
}

function isSame(a, b) {
    return a === b || (a !== null && b !== null && a[0] === b[0] && a[1] === b[1]);
}

function isSamePlace(a, b) {
    return a.id === b.id && isSame(a.cell, b.cell);
}

function compare(model, a, b) {
    if (a.id !== b.id) {
        return model.indexOf(a.id) - model.indexOf(b.id);
    }
    if (!isSame(a.cell, b.cell)) {
        // The places before and after a table lie around its cells.
        const order = point => point.cell ? point.cell[0] * 1000 + point.cell[1] : point.offset === 0 ? -1 : Infinity;
        return order(a) - order(b);
    }
    return a.offset - b.offset;
}

/** The character next to an offset as a person sees it: an emoji or a letter with its accents is one. */
function characterAt(text, offset, backward) {
    const near = backward ? [Math.max(0, offset - 64), offset] : [offset, offset + 64];
    const parts = [...new Intl.Segmenter(undefined, { granularity: 'grapheme' }).segment(text.slice(...near))];
    const length = (backward ? parts.at(-1) : parts[0]).segment.length;
    return backward ? [offset - length, offset] : [offset, offset + length];
}
