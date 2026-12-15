import { randomId } from '../../core/live-document.js';
import { BLOCK_STYLES, isText, MAX_TABLE_TEXT, MAX_TEXT, tidy } from '../../core/text/block-model.js';
import { format, lengthOf } from '../../core/text/runs.js';
import { isImage, isLink } from '../../core/text/url.js';
import { tidyBox } from './geometry.js';

const SLIDE_PROPERTIES = ['background', 'notes'];
const ELEMENT_PROPERTIES = ['box', 'text', 'style', 'image'];
const SHAPES = ['rectangle', 'rounded', 'ellipse', 'triangle', 'line', 'arrow'];
export const MAX_BLOCKS = 200;

/**
 * The slides and their elements. A unit that can be overwritten is one property: `slide/element/box`, or
 * `slide//notes` for a slide's own.
 */
export class DeckModel {
    constructor(slides = []) {
        this.slides = slides;
    }

    adopt(slides) {
        this.slides = slides;
    }

    slide(id) {
        return this.slides.find(slide => slide.id === id) ?? null;
    }

    element(slideId, id) {
        return this.slide(slideId)?.elements.find(element => element.id === id) ?? null;
    }

    read(key) {
        const [slideId, elementId, property] = key.split('/');
        const owner = elementId ? this.element(slideId, elementId) : this.slide(slideId);
        return owner ? owner[property] ?? emptyOf(property) : undefined;
    }

    // Slides and elements are replaced, not changed, so what is drawn can be compared with what is.
    write(key, value) {
        const [slideId, elementId, property] = key.split('/');
        const at = this.slides.findIndex(slide => slide.id === slideId);
        if (at < 0 || value === undefined) {
            return;
        }
        const set = owner => {
            const { [property]: _, ...rest } = owner;
            return isEmpty(value) ? rest : { ...rest, [property]: value };
        };
        const slide = this.slides[at];
        this.slides[at] = elementId ? { ...slide, elements: slide.elements.map(element => element.id === elementId ? set(element) : element) } : set(slide);
    }

    explode(op) {
        const properties = op.op === 'setSlide' ? SLIDE_PROPERTIES : op.op === 'setElement' ? ELEMENT_PROPERTIES : null;
        return properties && properties.filter(property => op[property] !== undefined && op[property] !== null)
            .map(property => ({ key: `${op.slide}/${op.element ?? ''}/${property}`, value: op[property], item: 0 }));
    }

    implode(units) {
        return units.filter(({ value }) => value !== undefined).map(({ key, value }) => {
            const [slide, element, property] = key.split('/');
            return element ? { op: 'setElement', slide, element, [property]: value } : { op: 'setSlide', slide, [property]: value };
        });
    }

    apply(op) {
        const slide = this.slide(op.slide);
        switch (op.op) {
            case 'insertSlide':
                if (!this.slide(op.slide.id)) {
                    insert(this.slides, { elements: [], ...op.slide }, op);
                }
                break;
            case 'removeSlide': this.slides = this.slides.filter(each => each !== slide); break;
            case 'moveSlide':
                if (slide) {
                    this.slides = this.slides.filter(each => each !== slide);
                    insert(this.slides, slide, op);
                }
                break;
            case 'insertElement':
                if (slide && !slide.elements.some(element => element.id === op.element.id)) {
                    this.#withElements(slide, elements => insert(elements, op.element, op));
                }
                break;
            case 'removeElement':
                if (slide) {
                    this.#withElements(slide, elements => remove(elements, op.element));
                }
                break;
            case 'moveElement': {
                const element = this.element(op.slide, op.element);
                if (element) {
                    this.#withElements(slide, elements => {
                        remove(elements, op.element);
                        insert(elements, element, op);
                    });
                }
                break;
            }
        }
    }

    #withElements(slide, change) {
        const elements = [...slide.elements];
        change(elements);
        this.slides[this.slides.indexOf(slide)] = { ...slide, elements };
    }

    invert(op) {
        const slideAt = this.slides.findIndex(slide => slide.id === (op.slide.id ?? op.slide));
        const slide = this.slides[slideAt];
        const placeOf = (items, at) => ({ after: items[at - 1]?.id ?? null, at });
        const elementAt = slide?.elements.findIndex(element => element.id === (op.element?.id ?? op.element)) ?? -1;
        switch (op.op) {
            case 'insertSlide': return slide ? [] : [{ op: 'removeSlide', slide: op.slide.id }];
            case 'removeSlide': return slide ? [{ op: 'insertSlide', ...placeOf(this.slides, slideAt), slide }] : [];
            case 'moveSlide': return slide ? [{ op: 'moveSlide', slide: op.slide, ...placeOf(this.slides, slideAt) }] : [];
            case 'insertElement': return slide && elementAt < 0 ? [{ op: 'removeElement', slide: op.slide, element: op.element.id }] : [];
            case 'removeElement': return elementAt < 0 ? [] : [{ op: 'insertElement', slide: op.slide, ...placeOf(slide.elements, elementAt), element: slide.elements[elementAt] }];
            case 'moveElement': return elementAt < 0 ? [] : [{ op: 'moveElement', slide: op.slide, element: op.element, ...placeOf(slide.elements, elementAt) }];
            default: return [];
        }
    }

    removes(op) {
        const prefix = op.op === 'removeSlide' ? `${op.slide}/` : op.op === 'removeElement' ? `${op.slide}/${op.element}/` : null;
        return prefix && (key => key.startsWith(prefix));
    }

    /** Changes to one slide or element that wait together are sent as one. */
    static merge(operations, op) {
        if (op.op !== 'setSlide' && op.op !== 'setElement') {
            return false;
        }
        for (let i = operations.length - 1; i >= 0; i--) {
            const earlier = operations[i];
            if (earlier.group !== undefined || !['setSlide', 'setElement', 'checkout', 'checkin'].includes(earlier.op)) {
                return false;
            }
            if (earlier.op === op.op && earlier.slide === op.slide && earlier.element === op.element) {
                operations[i] = { ...earlier, ...op };
                return true;
            }
        }
        return false;
    }
}

function emptyOf(property) {
    return { text: [], style: {} }[property] ?? (SLIDE_PROPERTIES.includes(property) ? '' : undefined);
}

function isEmpty(value) {
    return value === '' || (Array.isArray(value) && value.length === 0);
}

function insert(items, item, { after, at }) {
    const anchor = items.findIndex(each => each.id === after);
    items.splice(after === null || after === undefined ? 0 : anchor < 0 ? Math.min(at, items.length) : anchor + 1, 0, item);
}

function remove(items, id) {
    const at = items.findIndex(each => each.id === id);
    if (at >= 0) {
        items.splice(at, 1);
    }
}

/** Formats all of an element's text, for when it's selected and not being written in. */
export function changeText(blocks, command, value) {
    if (command === 'block') {
        return blocks.map(block => isText(block) ? tidy({ ...block, ...BLOCK_STYLES[value] }) : block);
    }
    const texts = blocks.filter(isText);
    if (command === 'bullet' || command === 'numbered') {
        const on = texts.length > 0 && texts.every(block => block.list === command);
        return blocks.map(block => isText(block) ? tidy({ ...block, ...(on ? { kind: 'paragraph' } : { kind: 'listItem', list: command }) }) : block);
    }
    const on = hasMark(blocks, command) ? undefined : true;
    const mark = runs => format(runs ?? [], 0, lengthOf(runs ?? []), { [command]: on });
    return blocks.map(block => isText(block) ? tidy({ ...block, text: mark(block.text) })
        : block.kind === 'table' ? { ...block, table: { ...block.table, rows: block.table.rows.map(row => row.map(mark)) } } : block);
}

export function hasMark(blocks, mark) {
    const runs = blocks.flatMap(block => block.kind === 'table' ? block.table.rows.flat(2) : block.text ?? []);
    return runs.length > 0 && runs.every(run => run[mark]);
}

export function copyOf(element) {
    return { ...element, id: randomId() };
}

/**
 * Slides or elements from the clipboard, which anything can have put there: only what this version knows, in the
 * shapes the server accepts, is taken over.
 */
export function cleanElements(raw) {
    return (Array.isArray(raw) ? raw : []).slice(0, 200).map(cleanElement).filter(Boolean);
}

export function cleanSlides(raw) {
    return (Array.isArray(raw) ? raw : []).slice(0, 100).map(slide => ({
        id: randomId(),
        ...(isColor(slide?.background) ? { background: slide.background } : {}),
        ...(typeof slide?.notes === 'string' && slide.notes ? { notes: slide.notes.slice(0, 32767) } : {}),
        elements: cleanElements(slide?.elements),
    }));
}

function cleanElement(raw) {
    if (!raw || !['text', 'shape', 'image'].includes(raw.kind) || typeof raw.box !== 'object' || raw.box === null) {
        return null;
    }
    const element = { id: randomId(), kind: raw.kind, box: tidyBox(raw.box) };
    if (raw.kind === 'image') {
        return isImage(raw.image?.source) ? { ...element, image: cleanImage(raw.image) } : null;
    }
    const style = cleanStyle(raw.style);
    const text = (Array.isArray(raw.text) ? raw.text : []).slice(0, MAX_BLOCKS).map(cleanBlock).filter(Boolean);
    return { ...element, ...(Object.keys(style).length > 0 ? { style } : {}), ...(text.length > 0 ? { text } : {}) };
}

function cleanImage({ source, alt }) {
    return { source, ...(typeof alt === 'string' && alt ? { alt: alt.slice(0, 1000) } : {}) };
}

function cleanStyle(raw = {}) {
    const style = {};
    const take = (name, accept) => accept(raw?.[name]) && (style[name] = raw[name]);
    take('fontSize', value => typeof value === 'number' && value >= 4 && value <= 400);
    take('strokeWidth', value => typeof value === 'number' && value >= 0 && value <= 100);
    ['color', 'fill', 'stroke'].forEach(name => take(name, isColor));
    take('align', value => ['left', 'center', 'right'].includes(value));
    take('vertical', value => ['top', 'middle', 'bottom'].includes(value));
    take('shape', value => SHAPES.includes(value));
    return style;
}

function cleanBlock(raw) {
    if (raw?.kind === 'divider') {
        return tidy({ id: randomId(), kind: 'divider' });
    }
    if (raw?.kind === 'table') {
        const rows = Array.isArray(raw.table?.rows) ? raw.table.rows.slice(0, 200) : [];
        const width = Math.min(Array.isArray(rows[0]) ? rows[0].length : 0, 30);
        const budget = { left: MAX_TABLE_TEXT };
        return width === 0 ? null : tidy({ id: randomId(), kind: 'table', table: { ...(raw.table.header === true ? { header: true } : {}), rows: rows.map(row => Array.from({ length: width }, (_, c) => cleanRuns(row?.[c], budget))) } });
    }
    if (!['paragraph', 'heading', 'listItem', 'quote', 'code'].includes(raw?.kind)) {
        return null;
    }
    return tidy({
        id: randomId(),
        kind: raw.kind,
        level: Number.isInteger(raw.level) && raw.level >= 0 && raw.level <= 6 ? (raw.kind === 'heading' ? Math.max(raw.level, 1) : raw.level) : undefined,
        list: ['bullet', 'numbered', 'check'].includes(raw.list) ? raw.list : undefined,
        checked: raw.checked === true,
        align: ['center', 'right'].includes(raw.align) ? raw.align : undefined,
        text: cleanRuns(raw.text),
    });
}

/** `budget` is how much text the rest of the block can still take. */
function cleanRuns(raw, budget = { left: MAX_TEXT }) {
    let left = Math.min(MAX_TEXT, budget.left);
    const take = text => {
        const taken = text.slice(0, left);
        left -= taken.length;
        budget.left -= taken.length;
        return taken;
    };
    return (Array.isArray(raw) ? raw : []).slice(0, 5000).filter(run => typeof run?.text === 'string').map(run => ({ ...run, text: take(run.text) })).filter(run => run.text).map(run => ({
        text: run.text,
        ...Object.fromEntries(['bold', 'italic', 'underline', 'strike', 'code'].filter(mark => run[mark] === true).map(mark => [mark, true])),
        ...(isLink(run.link) ? { link: run.link } : {}),
    }));
}

export function isColor(value) {
    return typeof value === 'string' && /^#[0-9a-f]{6}$/i.test(value);
}
