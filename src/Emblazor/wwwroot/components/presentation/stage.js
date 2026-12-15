import { classList } from '../../core/dom.js';
import { BlockModel, newBlock } from '../../core/text/block-model.js';
import { at, TextSurface } from '../../core/text/surface.js';
import { boundsOf, boundsOfAll, HANDLES, HEIGHT, resize, rotationTowards, snap, tidyBox, WIDTH } from './geometry.js';
import { MAX_BLOCKS } from './model.js';
import { dress, keepScale, place, renderElement, renderShape } from './render.js';

const DRAG_FROM = 3;
const STEP = 10;
const TURN = 15;

/**
 * The slide being edited. It draws from the model and reports what the person did: nothing here changes the model.
 *
 * The host's part: `reserve(ids)` returns whether elements can be changed, `taken(id)` names who has one, `selected()`
 * is told when the selection or the caret moved, `setBoxes(boxes, join)` and `setText(id, text, join)` make a change and
 * return whether it was made, `dropOn(slide, ids)` takes elements dragged onto another slide, and `ended(id, height)`
 * hears that text was left and how much room it needs. `command(name)`, `files(files)`, `tell(message)`, `undo()`,
 * `redo()` and `labelOf(element)` do what they say.
 */
export class Stage {
    #nodes = new Map();
    #abort = new AbortController();
    #drag = null;
    #preview = new Map();

    constructor(element, { model, classes, text, host }) {
        this.element = element;
        this.model = model;
        this.text = text;
        this.host = host;
        this.slideId = null;
        this.selection = new Set();
        this.editing = null;
        this.editable = false;

        this.canvas = document.createElement('div');
        this.canvas.dataset.eDeckCanvas = '';
        this.canvas.tabIndex = -1;
        this.canvas.setAttribute('role', 'group');
        this.slide = document.createElement('div');
        this.slide.className = classList(classes.slide).join(' ');
        this.slide.dataset.eSlide = '';
        this.overlay = document.createElement('div');
        this.overlay.dataset.eDeckOverlay = '';
        this.overlay.setAttribute('aria-hidden', 'true');
        this.canvas.append(this.slide, this.overlay);
        element.replaceChildren(this.canvas);
        this.stopScaling = keepScale(this.canvas);
        this.#listen();
    }

    dispose() {
        this.endEdit();
        this.stopScaling();
        this.#abort.abort();
    }

    get elements() {
        return this.model.slide(this.slideId)?.elements ?? [];
    }

    get selected() {
        return this.elements.filter(element => this.selection.has(element.id));
    }

    // ── Drawing ──

    show(slideId) {
        if (slideId !== this.slideId) {
            this.endEdit();
            this.cancel();
            this.selection.clear();
            this.slideId = slideId;
        }
        this.draw();
    }

    draw() {
        const slide = this.model.slide(this.slideId);
        this.canvas.hidden = !slide;
        this.slide.style.background = slide?.background ?? '';
        const focused = [...this.#nodes].find(([, { node }]) => node === document.activeElement)?.[0];
        const present = new Set(this.elements.map(element => element.id));
        for (const [id, { node }] of [...this.#nodes]) {
            if (!present.has(id)) {
                if (this.editing?.id === id) {
                    this.#stopEditing();
                }
                node.remove();
                this.#nodes.delete(id);
                this.selection.delete(id);
            }
        }
        let next = this.slide.firstElementChild;
        for (const element of this.elements) {
            const before = this.#nodes.get(element.id)?.node;
            const node = this.#draw(element);
            if (next === before) {
                next = node;
            }
            if (next === node) {
                next = next.nextElementSibling;
            } else {
                this.slide.insertBefore(node, next);
            }
        }
        this.drawTaken();
        this.drawSelection();
        if (focused && document.activeElement !== this.#nodes.get(focused)?.node) {
            (this.#nodes.get(focused)?.node ?? this.canvas).focus({ preventScroll: true });
        }
    }

    #draw(element) {
        const drawn = this.#nodes.get(element.id);
        if (drawn?.element === element) {
            return drawn.node;
        }
        if (this.editing?.id === element.id) {
            this.#refreshEdited(element, drawn.node);
            this.#nodes.set(element.id, { element, node: drawn.node });
            return drawn.node;
        }
        const node = renderElement(element);
        node.tabIndex = 0;
        node.setAttribute('role', 'group');
        node.setAttribute('aria-label', this.host.labelOf(element));
        const text = node.querySelector('[data-e-element-text]');
        if (text && this.editable && isEmpty(element.text)) {
            text.dataset.placeholder = element.kind === 'shape' ? '' : element.text?.[0]?.kind === 'heading' ? this.text.slideTitle : this.text.slideText;
        }
        place(node, this.#preview.get(element.id) ?? element.box);
        drawn?.node.replaceWith(node);
        this.#nodes.set(element.id, { element, node });
        return node;
    }

    #refreshEdited(element, node) {
        place(node, element.box);
        node.querySelector(':scope > svg')?.replaceWith(renderShape(element.box, element.style ?? {}));
        dress(node.querySelector('[data-e-element-text]'), element.style ?? {});
        const { editing } = this;
        if (element.text !== editing.text) {
            editing.text = element.text;
            editing.blocks.adopt(element.text?.length ? element.text : [newBlock()]);
            editing.surface.sync();
        }
    }

    setEditable(on) {
        if (on === this.editable) {
            return;
        }
        this.editable = on;
        this.canvas.toggleAttribute('data-editable', on);
        if (!on) {
            this.cancel();
        }
        // What an empty text box says about itself depends on whether it can be written in.
        for (const [id, drawn] of this.#nodes) {
            drawn.element = id === this.editing?.id ? drawn.element : null;
        }
        if (this.editing) {
            const had = this.editing.surface.hasFocus;
            this.editing.surface.editable = on;
            if (on && had) {
                this.editing.surface.focus();
            }
        }
        this.draw();
    }

    drawTaken() {
        for (const [id, { node }] of this.#nodes) {
            const by = this.host.taken(id);
            if (by === null) {
                delete node.dataset.taken;
                node.removeAttribute('title');
            } else {
                node.dataset.taken = by;
                node.title = this.text.takenBy.replace('{0}', by);
            }
        }
    }

    drawSelection() {
        const { selected } = this;
        for (const [id, { node }] of this.#nodes) {
            node.toggleAttribute('data-selected', this.selection.has(id));
        }
        const parts = selected.map(element => {
            const box = document.createElement('div');
            box.dataset.eDeckBox = '';
            place(box, this.#preview.get(element.id) ?? element.box);
            if (selected.length === 1 && this.editable && this.host.taken(element.id) === null) {
                const flat = ['line', 'arrow'].includes(element.style?.shape);
                for (const name of [...(flat ? ['e', 'w'] : HANDLES), 'rotate']) {
                    const handle = document.createElement('span');
                    handle.dataset.eDeckHandle = name;
                    if (name === 'rotate') {
                        handle.title = this.text.rotate;
                    }
                    box.append(handle);
                }
            }
            return box;
        });
        const lines = (this.#drag?.guides ?? []).map(guide => {
            const line = document.createElement('div');
            line.dataset.eDeckGuide = guide.x === undefined ? 'y' : 'x';
            line.style[guide.x === undefined ? 'top' : 'left'] = guide.x === undefined ? `${guide.y / HEIGHT * 100}%` : `${guide.x / WIDTH * 100}%`;
            return line;
        });
        const band = this.#drag?.band;
        if (band) {
            const area = document.createElement('div');
            area.dataset.eDeckBand = '';
            place(area, band);
            lines.push(area);
        }
        this.overlay.replaceChildren(...parts, ...lines);
    }

    // ── Selection ──

    select(ids, { focus = true } = {}) {
        const wanted = new Set(ids);
        if (this.editing && !(wanted.size === 1 && wanted.has(this.editing.id))) {
            this.endEdit();
        }
        this.selection = wanted;
        this.drawSelection();
        if (focus && !this.editing) {
            this.focus();
        }
        this.host.selected();
    }

    focus() {
        (this.#nodes.get(this.selected.at(-1)?.id)?.node ?? this.canvas).focus({ preventScroll: true });
    }

    // ── Writing ──

    /** Puts the caret into an element's text: at a place on the screen, or at the end, or around all of it. */
    edit(id, { point = null, all = false } = {}) {
        const element = this.model.element(this.slideId, id);
        if (!element || element.kind === 'image' || !this.editable || this.editing?.id === id || !this.host.reserve([id])) {
            return;
        }
        this.endEdit();
        this.selection = new Set([id]);
        const { node } = this.#nodes.get(id);
        const text = node.querySelector('[data-e-element-text]');
        delete text.dataset.placeholder;
        const content = document.createElement('div');
        text.replaceChildren(content);
        node.dataset.editing = '';
        const blocks = new BlockModel(element.text?.length ? element.text : [newBlock()]);
        const surface = new TextSurface(content, {
            model: blocks,
            classes: {},
            text: this.text,
            host: {
                taken: () => null,
                accepts: block => block.kind !== 'image',
                tell: message => this.host.tell(message),
                reserve: () => this.host.reserve([id]) ? null : Promise.resolve(false),
                commit: (operations, { join = null } = {}) => this.#commit(id, operations, join),
                moved: () => this.host.selected(),
                files: files => this.host.files(files),
                undo: () => this.host.undo(),
                redo: () => this.host.redo(),
            },
        });
        content.setAttribute('aria-label', this.host.labelOf(element));
        this.editing = { id, surface, blocks, text: element.text };
        surface.editable = true;
        const last = blocks.blocks.at(-1);
        const end = last.kind === 'table' ? { id: last.id, cell: [0, 0], offset: Infinity } : at(last.id, Infinity);
        surface.range = { anchor: all ? at(blocks.blocks[0].id, 0) : end, focus: end };
        surface.focus();
        const clicked = point && surface.pointFrom(...point);
        if (clicked) {
            surface.select(clicked);
        }
        this.drawSelection();
        this.host.selected();
    }

    #commit(id, operations, join) {
        const { editing } = this;
        const next = new BlockModel(editing.blocks.blocks);
        operations.forEach(operation => next.apply(operation));
        if (next.blocks.length > MAX_BLOCKS) {
            this.host.tell(this.text.textTooLong);
            return false;
        }
        // What is drawn again because of this change has to find the text as the surface is about to draw it itself.
        const before = editing.text;
        editing.text = next.blocks;
        if (!this.host.setText(id, next.blocks, join && `${id} ${join}`)) {
            editing.text = before;
            return false;
        }
        editing.blocks.adopt(next.blocks);
        return true;
    }

    endEdit() {
        if (!this.editing) {
            return;
        }
        const { id } = this.editing;
        const { node } = this.#nodes.get(id);
        const needed = node.querySelector('[data-e-element-text] > div').offsetHeight;
        const hadFocus = this.editing.surface.hasFocus;
        this.#stopEditing();
        this.#nodes.get(id).element = null;
        this.draw();
        if (hadFocus) {
            this.#nodes.get(id)?.node.focus({ preventScroll: true });
        }
        this.host.ended(id, needed);
    }

    #stopEditing() {
        this.editing.surface.dispose();
        this.editing = null;
    }

    /** How high an element's text is at the width it has, in slide units. */
    heightOf(element) {
        const node = renderElement(element);
        node.style.visibility = 'hidden';
        this.slide.append(node);
        const height = node.querySelector('[data-e-element-text] > div').offsetHeight;
        node.remove();
        return height;
    }

    // ── Dragging ──

    /** A place on the screen, on the slide. */
    toSlide(x, y) {
        const box = this.canvas.getBoundingClientRect();
        return [(x - box.left) / box.width * WIDTH, (y - box.top) / box.height * HEIGHT];
    }

    cancel() {
        if (!this.#drag) {
            return;
        }
        this.#drag = null;
        this.#preview.clear();
        for (const [, { element, node }] of this.#nodes) {
            element && place(node, element.box);
        }
        this.drawSelection();
    }

    #onDown(event) {
        if (event.button !== 0 || event.target.closest('[data-editing]')) {
            return;
        }
        const handle = event.target.closest('[data-e-deck-handle]')?.dataset.eDeckHandle ?? null;
        const id = event.target.closest('[data-e-element]')?.dataset.eElement ?? null;
        const adds = event.shiftKey || event.ctrlKey || event.metaKey;
        // Writing in the element stays possible while a handle of it is dragged.
        if (!handle) {
            this.endEdit();
            event.preventDefault();
            if (id && adds) {
                this.select(this.selection.has(id) ? [...this.selection].filter(each => each !== id) : [...this.selection, id]);
            } else if (id && !this.selection.has(id)) {
                this.select([id]);
            } else if (!id && !adds) {
                this.select([]);
            } else {
                this.focus();
            }
        } else {
            event.preventDefault();
        }
        if (id && !this.selection.has(id)) {
            return;
        }
        this.#drag = {
            id, handle, kind: handle === 'rotate' ? 'rotate' : handle ? 'resize' : id ? 'move' : 'band',
            from: this.toSlide(event.clientX, event.clientY), x: event.clientX, y: event.clientY, started: false, guides: [], kept: adds ? [...this.selection] : [],
        };
    }

    #onMove(event) {
        const drag = this.#drag;
        if (!drag) {
            return;
        }
        if (!drag.started) {
            if (Math.hypot(event.clientX - drag.x, event.clientY - drag.y) < DRAG_FROM) {
                return;
            }
            if (drag.kind !== 'band' && (!this.editable || !this.host.reserve([...this.selection]))) {
                this.#drag = null;
                return;
            }
            drag.started = true;
            // Only now: a captured pointer's click and double click would go to the stage and not to what is under it.
            this.element.setPointerCapture(event.pointerId);
            drag.boxes = new Map(this.selected.map(element => [element.id, element.box]));
        }
        const [x, y] = this.toSlide(event.clientX, event.clientY);
        const [dx, dy] = [x - drag.from[0], y - drag.from[1]];
        if (drag.kind === 'band') {
            drag.band = { x: Math.min(x, drag.from[0]), y: Math.min(y, drag.from[1]), width: Math.abs(dx), height: Math.abs(dy) };
            const touched = this.elements.filter(element => overlaps(boundsOf(element.box), drag.band)).map(element => element.id);
            this.selection = new Set([...drag.kept, ...touched]);
        } else if (drag.kind === 'move') {
            this.#moveBy(drag, dx, dy, event);
        } else {
            const [[id, box]] = drag.boxes;
            const keepRatio = (this.model.element(this.slideId, id)?.kind === 'image') !== event.shiftKey;
            this.#preview.set(id, drag.kind === 'rotate'
                ? { ...box, rotation: rotationTowards(box, x, y, { steps: event.shiftKey }) }
                : resize(box, drag.handle, dx, dy, { keepRatio }));
        }
        for (const [id, box] of this.#preview) {
            const drawn = this.#nodes.get(id);
            drawn && place(drawn.node, box);
        }
        this.drawSelection();
    }

    #moveBy(drag, dx, dy, event) {
        if (event.shiftKey) {
            [dx, dy] = Math.abs(dx) > Math.abs(dy) ? [dx, 0] : [0, dy];
        }
        const moved = () => [...drag.boxes].map(([id, box]) => [id, { ...box, x: box.x + dx, y: box.y + dy }]);
        drag.guides = [];
        if (!event.altKey) {
            const others = this.elements.filter(element => !drag.boxes.has(element.id)).map(element => boundsOf(element.box));
            const pulled = snap(boundsOfAll(moved().map(([, box]) => box)), others);
            [dx, dy] = [dx + pulled.dx, dy + pulled.dy];
            drag.guides = pulled.guides;
        }
        this.#preview = new Map(moved());
    }

    #onUp(event) {
        const drag = this.#drag;
        if (!drag) {
            return;
        }
        const boxes = new Map([...this.#preview].filter(([id]) => this.model.element(this.slideId, id)).map(([id, box]) => [id, tidyBox(box)]));
        this.cancel();
        if (!drag.started) {
            if (drag.kind === 'move' && this.selection.size > 1 && drag.kept.length === 0) {
                this.select([drag.id]);
            }
            return;
        }
        if (drag.kind === 'band') {
            this.select([...this.selection]);
            return;
        }
        const target = drag.kind === 'move' ? document.elementFromPoint(event.clientX, event.clientY)?.closest('[data-e-deck-item]')?.dataset.eDeckItem : null;
        if (target && target !== this.slideId) {
            this.host.dropOn(target, [...boxes.keys()]);
        } else if (boxes.size > 0) {
            this.host.setBoxes(boxes);
        }
    }

    // ── Events ──

    #listen() {
        const { signal } = this.#abort;
        const on = (target, type, handler) => target.addEventListener(type, handler, { signal });
        // Around the slide too, so something half off it can be reached and a selection can start outside.
        on(this.element, 'pointerdown', event => this.#onDown(event));
        on(this.element, 'pointermove', event => this.#onMove(event));
        on(this.element, 'pointerup', event => this.#onUp(event));
        on(this.element, 'pointercancel', () => this.cancel());
        on(this.element, 'dblclick', event => {
            const id = event.target.closest('[data-e-element]')?.dataset.eElement;
            if (id && !event.target.closest('[data-editing]')) {
                this.edit(id, { point: [event.clientX, event.clientY] });
            }
        });
        on(this.canvas, 'click', event => {
            if (event.target.closest('a[href]') && this.canvas.dataset.editable !== undefined) {
                event.preventDefault();
            }
        });
        on(this.canvas, 'focusin', event => {
            const id = event.target.dataset.eElement;
            if (id && !this.selection.has(id)) {
                this.select([id], { focus: false });
            }
        });
        on(this.canvas, 'keydown', event => this.#onKey(event));
    }

    #onKey(event) {
        if (event.isComposing) {
            return;
        }
        if (event.key === 'Escape') {
            if (this.#drag || this.editing || this.selection.size > 0) {
                event.preventDefault();
                this.#drag ? this.cancel() : this.editing ? this.endEdit() : this.select([]);
            }
            return;
        }
        if (this.editing) {
            return;
        }
        const command = event.ctrlKey || event.metaKey;
        const key = event.key.toLowerCase();
        const act = run => {
            event.preventDefault();
            run();
        };
        const arrow = { arrowleft: [-1, 0], arrowright: [1, 0], arrowup: [0, -1], arrowdown: [0, 1] }[key];
        if (command && key === 'z') {
            act(() => event.shiftKey ? this.host.redo() : this.host.undo());
        } else if (command && key === 'y') {
            act(() => this.host.redo());
        } else if (command && key === 'a') {
            act(() => this.select(this.elements.map(element => element.id)));
        } else if (this.selection.size === 0) {
            return;
        } else if (arrow) {
            act(() => this.#nudge(arrow, event));
        } else if (key === 'delete' || key === 'backspace') {
            act(() => this.host.command('delete'));
        } else if (command && ['d', 'b', 'i', 'u'].includes(key)) {
            act(() => this.host.command({ d: 'duplicate', b: 'bold', i: 'italic', u: 'underline' }[key]));
        } else if (this.selection.size === 1 && (key === 'enter' || key === 'f2')) {
            act(() => this.edit(this.selected[0].id));
        } else if (this.selection.size === 1 && !command && !event.altKey && [...event.key].length === 1 && key !== ' ') {
            // The character itself arrives in the text as it would have without this.
            this.edit(this.selected[0].id);
        }
    }

    #nudge([x, y], { shiftKey, altKey, ctrlKey, metaKey }) {
        const ids = [...this.selection];
        if (!this.editable || !this.host.reserve(ids)) {
            return;
        }
        const step = ctrlKey || metaKey ? 1 : STEP;
        this.host.setBoxes(new Map(this.selected.map(({ id, box }) => [id, tidyBox(
            altKey ? { ...box, rotation: (box.rotation ?? 0) + (x || y) * TURN }
                : shiftKey ? { ...box, width: Math.max(1, box.width + x * step), height: Math.max(1, box.height + y * step) }
                : { ...box, x: box.x + x * step, y: box.y + y * step })])), `nudge ${ids.join(' ')}`);
    }
}

function isEmpty(text) {
    return (text ?? []).every(block => ['paragraph', 'heading'].includes(block.kind) && !block.text?.length);
}

function overlaps(a, b) {
    return a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;
}
