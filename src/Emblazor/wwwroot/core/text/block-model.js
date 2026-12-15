import { randomId } from '../live-document.js';
import { join, lengthOf, slice, textOf } from './runs.js';

const TEXT_KINDS = new Set(['paragraph', 'heading', 'listItem', 'quote', 'code']);

export const MAX_INDENT = 8;
export const MAX_TEXT = 32767;
export const MAX_TABLE_TEXT = 4 * MAX_TEXT;

/** The kinds a style list offers, by the name its option has. */
export const BLOCK_STYLES = {
    paragraph: { kind: 'paragraph' },
    heading1: { kind: 'heading', level: 1 },
    heading2: { kind: 'heading', level: 2 },
    heading3: { kind: 'heading', level: 3 },
    quote: { kind: 'quote' },
    code: { kind: 'code' },
};

export function styleName(block) {
    return block.kind === 'heading' ? `heading${Math.min(block.level, 3)}` : BLOCK_STYLES[block.kind] ? block.kind : 'paragraph';
}

export function isText(block) {
    return TEXT_KINDS.has(block.kind);
}

/** How many places a caret can be in, less one. Something that isn't text has a place before it and one after. */
export function sizeOf(block) {
    return isText(block) ? lengthOf(block.text) : 1;
}

export function newBlock(kind = 'paragraph', values = {}) {
    return tidy({ id: randomId(), kind, ...values });
}

/** The block without the properties its kind doesn't have and without empty ones, so equal content is equal JSON. */
export function tidy({ id, kind, level, list, checked, align, text, image, table }) {
    const block = { id, kind };
    if (kind === 'heading') {
        block.level = level ?? 1;
    }
    if (kind === 'listItem') {
        block.list = list ?? 'bullet';
        if (level) {
            block.level = Math.min(level, MAX_INDENT);
        }
        if (block.list === 'check' && checked) {
            block.checked = true;
        }
    }
    if (align && align !== 'left' && (kind === 'paragraph' || kind === 'heading' || kind === 'image')) {
        block.align = align;
    }
    if (TEXT_KINDS.has(kind)) {
        const runs = join(text ?? []);
        if (runs.length > 0) {
            block.text = kind === 'code' ? [{ text: runs.map(run => run.text).join('') }] : runs;
        }
    } else if (kind === 'image') {
        block.image = image;
    } else if (kind === 'table') {
        block.table = table;
    }
    return block;
}

/** A block from outside as blocks short enough to save, broken between lines or words, or null for a table with too much. */
export function divide(block) {
    if (block.kind === 'table') {
        const lengths = block.table.rows.flat().map(lengthOf);
        return lengths.some(length => length > MAX_TEXT) || lengths.reduce((a, b) => a + b, 0) > MAX_TABLE_TEXT ? null : [block];
    }
    if (!isText(block) || sizeOf(block) <= MAX_TEXT) {
        return [block];
    }
    const text = textOf(block.text);
    const parts = [];
    for (let from = 0; from < text.length;) {
        const next = text.slice(from, from + MAX_TEXT);
        const isLast = from + next.length === text.length;
        const line = next.lastIndexOf('\n');
        const end = isLast ? next.length : line > 0 ? line : next.lastIndexOf(' ') + 1 || (/[\uD800-\uDBFF]$/.test(next) ? next.length - 1 : next.length);
        parts.push({ ...block, text: slice(block.text, from, from + end) });
        from += !isLast && end === line ? end + 1 : end;
    }
    return parts;
}

/** Blocks in order, found by id. */
export class BlockModel {
    constructor(blocks = []) {
        this.adopt(blocks);
    }

    adopt(blocks) {
        this.blocks = [...blocks];
        this.byId = new Map(blocks.map(block => [block.id, block]));
    }

    get(id) {
        return this.byId.get(id) ?? null;
    }

    indexOf(id) {
        return this.blocks.indexOf(this.byId.get(id));
    }

    set(block) {
        const at = this.indexOf(block.id);
        if (at >= 0) {
            this.blocks[at] = block;
            this.byId.set(block.id, block);
        }
    }

    /** Applies a structural operation, or `setBlock`. An insert of what's there already does nothing. */
    apply(op) {
        if (op.op === 'setBlock') {
            this.set(op.block);
        } else if (op.op === 'insertBlock' && !this.byId.has(op.block.id)) {
            this.byId.set(op.block.id, op.block);
            this.blocks.splice(this.#place(op), 0, op.block);
        } else if (op.op === 'removeBlock' && this.byId.has(op.id)) {
            this.blocks.splice(this.indexOf(op.id), 1);
            this.byId.delete(op.id);
        } else if (op.op === 'moveBlock' && this.byId.has(op.id)) {
            const block = this.byId.get(op.id);
            this.blocks.splice(this.indexOf(op.id), 1);
            this.blocks.splice(this.#place(op), 0, block);
        }
    }

    invert(op) {
        const at = this.indexOf(op.id ?? op.block.id);
        const place = { after: this.blocks[at - 1]?.id ?? null, at };
        switch (op.op) {
            case 'insertBlock': return at < 0 ? [{ op: 'removeBlock', id: op.block.id }] : [];
            case 'removeBlock': return at < 0 ? [] : [{ op: 'insertBlock', ...place, block: this.blocks[at] }];
            case 'moveBlock': return at < 0 ? [] : [{ op: 'moveBlock', id: op.id, ...place }];
            default: return [];
        }
    }

    #place({ after, at }) {
        if (after === null || after === undefined) {
            return 0;
        }
        const anchor = this.indexOf(after);
        return anchor < 0 ? Math.min(at, this.blocks.length) : anchor + 1;
    }
}

/**
 * Changes tried out on top of a model without touching it. What comes out is the shortest list of operations: a block
 * changed twice is set once, and one that was added and removed isn't mentioned.
 */
export class Draft {
    #model;
    #order = null;
    #changed = new Map();
    #added = new Set();
    #operations = [];

    constructor(model) {
        this.#model = model;
    }

    get operations() {
        return this.#operations;
    }

    get blocks() {
        return (this.#order ?? this.#model.blocks.map(block => block.id)).map(id => this.get(id));
    }

    /** The blocks that existed before and are changed, moved or removed. */
    get touched() {
        return [...new Set(this.#operations.filter(op => op.op !== 'insertBlock').map(op => op.id ?? op.block.id))];
    }

    get(id) {
        return this.#changed.has(id) ? this.#changed.get(id) : this.#model.get(id);
    }

    indexOf(id) {
        return this.#order ? this.#order.indexOf(id) : this.#model.indexOf(id);
    }

    at(index) {
        return this.#order ? this.get(this.#order[index]) : this.#model.blocks[index] && this.get(this.#model.blocks[index].id);
    }

    get length() {
        return this.#order?.length ?? this.#model.blocks.length;
    }

    set(changed) {
        const block = tidy(changed);
        const before = this.get(block.id);
        if (JSON.stringify(before) === JSON.stringify(block)) {
            return;
        }
        this.#changed.set(block.id, block);
        const at = this.#operations.findIndex(op => op.block?.id === block.id);
        if (at >= 0) {
            this.#operations[at] = { ...this.#operations[at], block };
        } else {
            this.#operations.push({ op: 'setBlock', block });
        }
    }

    insertAfter(id, added) {
        const block = tidy(added);
        const at = id === null ? 0 : this.indexOf(id) + 1;
        this.#ids.splice(at, 0, block.id);
        this.#changed.set(block.id, block);
        this.#added.add(block.id);
        this.#operations.push({ op: 'insertBlock', after: id, at, block });
        return block;
    }

    remove(id) {
        const removedAt = this.indexOf(id);
        this.#ids.splice(removedAt, 1);
        this.#changed.set(id, null);
        this.#operations = this.#operations.filter(op => op.block?.id !== id && op.id !== id);
        if (this.#added.delete(id)) {
            // Whatever was placed below it needs another neighbour.
            this.#operations = this.#operations.map(op => op.after === id ? { ...op, after: this.#ids[removedAt - 1] ?? null, at: removedAt } : op);
            return;
        }
        this.#operations.push({ op: 'removeBlock', id });
    }

    move(id, after) {
        this.#ids.splice(this.indexOf(id), 1);
        const at = after === null ? 0 : this.indexOf(after) + 1;
        this.#ids.splice(at, 0, id);
        this.#operations.push({ op: 'moveBlock', id, after, at });
    }

    get #ids() {
        return this.#order ??= this.#model.blocks.map(block => block.id);
    }
}
