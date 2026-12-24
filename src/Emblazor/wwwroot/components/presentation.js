import { actionForm } from '../core/action.js';
import { DocumentShell, download, fill } from '../core/document-shell.js';
import { onClipboard, slot, strings } from '../core/dom.js';
import { ask, chooseFile, openMenu, toolbarKeys } from '../core/editor-ui.js';
import { IMAGE_TYPES, imagesIn, uploadImage } from '../core/images.js';
import { LiveDocument, randomId } from '../core/live-document.js';
import { BLOCK_STYLES, newBlock, styleName } from '../core/text/block-model.js';
import { plainText } from '../core/text/html.js';
import { changeTable, newTable, TABLE_COMMANDS } from '../core/text/tables.js';
import { isImage, toLink } from '../core/text/url.js';
import { read, write } from './presentation/clipboard.js';
import { boundsOfAll, HEIGHT, tidyBox, WIDTH } from './presentation/geometry.js';
import { changeText, cleanSlides, copyOf, DeckModel, hasMark } from './presentation/model.js';
import { renderSlide } from './presentation/render.js';
import { SlideShow } from './presentation/show.js';
import { SlideList } from './presentation/slide-list.js';
import { Stage } from './presentation/stage.js';

const MAX_FILE = 10 * 1024 * 1024;
const FONT_SIZE = 24;
const FILL = '#2563eb';
const FORMAT = 'emblazor-slides';
const MARKS = ['bold', 'italic', 'underline'];

export function init(root) {
    return new Presentation(root);
}

class Presentation {
    #abort = new AbortController();
    #held = new Set();
    #loaded = false;
    #shown = null;

    constructor(root) {
        this.root = root;
        this.text = JSON.parse(root.dataset.eText);
        this.classes = JSON.parse(root.dataset.eClasses);
        this.form = actionForm(root);
        this.readOnly = root.hasAttribute('data-e-readonly');
        this.preview = document.querySelector('[data-e-static-preview]') !== null;
        this.toolbar = slot(root, 'toolbar');
        this.notes = slot(root, 'notes');
        this.shell = new DocumentShell(root, { text: this.text, buttonClass: this.classes.button, readOnly: this.readOnly });

        const embedded = slot(root, 'data').textContent;
        const data = embedded ? JSON.parse(embedded) : { revision: 0, slides: [] };
        this.model = new DeckModel(data.slides);
        const shared = { model: this.model, classes: this.classes, text: this.text };
        this.stage = new Stage(slot(root, 'stage'), { ...shared, host: this.#stageHost() });
        this.list = new SlideList(slot(root, 'slides'), { ...shared, host: this.#listHost() });
        this.live = new LiveDocument({
            form: this.form,
            documentId: root.dataset.eDocument,
            revision: data.revision,
            readOnly: this.readOnly,
            preview: this.preview,
            strings: this.text,
            tool: this.#tool(),
        });
        this.#listen();
        if (embedded) {
            this.#show();
        } else {
            void this.live.reload();
        }
    }

    update() {
        if (this.#loaded) {
            slot(this.root, 'app').removeAttribute('data-e-reserved');
            slot(this.root, 'static').hidden = true;
            this.shell.showStatus();
        }
    }

    dispose() {
        this.#shown?.close();
        this.live.dispose();
        this.stage.dispose();
        this.list.dispose();
        this.#abort.abort();
        this.menu?.remove();
    }

    #show() {
        this.#loaded = true;
        this.update();
        this.#open(this.model.slides[0]?.id ?? null);
        this.#onEditable();
    }

    get #slide() {
        return this.model.slide(this.stage.slideId);
    }

    // ── Saving ──

    #tool() {
        const { model } = this;
        return {
            merge: DeckModel.merge,
            read: key => model.read(key),
            write: (key, value) => model.write(key, value),
            explode: op => model.explode(op),
            implode: units => model.implode(units),
            invert: op => model.invert(op),
            removes: op => model.removes(op),
            apply: op => model.apply(op),
            checkOut: target => ({ op: 'checkout', ...partsOf(target) }),
            checkIn: target => ({ op: 'checkin', ...partsOf(target) }),
            targetOf: op => `${op.slide}/${op.element}`,
            reload: () => this.#reload(),
            changed: () => this.#draw(),
            state: (name, message) => this.shell.state(name, message),
            editable: () => this.#onEditable(),
            checkouts: () => {
                this.stage.drawTaken();
                this.stage.drawSelection();
            },
            taken: (target, by) => {
                this.#held.delete(target);
                if (this.stage.editing && target === this.#targetOf(this.stage.editing.id)) {
                    this.stage.endEdit();
                }
                this.shell.tell(fill(this.text.takenBy, by ?? this.text.someone));
            },
            lost: items => this.shell.listLost(items.map(item => this.#describeLost(item))),
            refused: message => this.shell.refuse(message, () => this.#export()),
        };
    }

    #describeLost({ key, value, op, why }) {
        const [slideId, elementId] = key ? key.split('/') : [op.slide?.id ?? op.slide, op.element?.id ?? op.element];
        const at = this.model.slides.findIndex(slide => slide.id === slideId);
        const element = op?.element?.id ? op.element : elementId ? this.model.element(slideId, elementId) : null;
        const said = typeof value === 'string' ? value : Array.isArray(value) ? plainText(value) : element ? this.#labelOf(element) : '';
        return { name: at < 0 ? this.text.slide : fill(this.text.slideNumber, at + 1, this.model.slides.length), content: said.slice(0, 500), why };
    }

    async #reload() {
        const data = await this.live.request('load', {});
        if (!data?.content || this.live.hasUnsavedStructure) {
            return false;
        }
        // What isn't saved yet stays as it was typed.
        const kept = [];
        const stored = new DeckModel(data.content.slides);
        for (const key of unitsOf(stored.slides)) {
            if (this.live.hasUnsaved(key)) {
                kept.push([key, this.live.settleRead(key, stored.read(key))]);
            }
        }
        this.model.adopt(data.content.slides);
        kept.forEach(([key, value]) => this.model.write(key, value));
        if (this.#loaded) {
            this.#draw();
        } else {
            this.#show();
        }
    }

    #onEditable() {
        const on = this.#loaded && this.live?.isEditable === true;
        this.stage.setEditable(on);
        this.list.editable = on;
        this.notes.readOnly = !on;
        this.root.toggleAttribute('data-paused', this.#loaded && !on && !this.readOnly);
        for (const control of this.toolbar.querySelectorAll('button, select, input')) {
            control.disabled = !on && control.dataset.eCommand !== 'present';
        }
    }

    // ── Drawing ──

    #open(id) {
        this.lastPlace = Math.max(0, this.model.slides.findIndex(slide => slide.id === id));
        this.stage.show(id);
        this.#giveBack(target => target.startsWith(`${id}/`));
        this.#draw();
    }

    #draw() {
        if (!this.#loaded) {
            return;
        }
        const { slides } = this.model;
        if (!this.#slide && slides.length > 0) {
            // Somebody removed the open slide: what took its place is the nearest to where this person was.
            this.stage.show(slides[Math.min(this.lastPlace ?? 0, slides.length - 1)].id);
        }
        this.lastPlace = Math.max(0, slides.indexOf(this.#slide));
        this.stage.draw();
        this.list.show(this.stage.slideId);
        const notes = this.#slide?.notes ?? '';
        if (this.notes.value !== notes) {
            const { selectionStart, selectionEnd } = this.notes;
            this.notes.value = notes;
            document.activeElement === this.notes && this.notes.setSelectionRange(selectionStart, selectionEnd);
        }
        this.#shown?.draw();
        this.#drawToolbar();
    }

    #drawToolbar() {
        const { editing, selected } = this.stage;
        const format = editing?.surface.range ? editing.surface.format : null;
        const texts = selected.filter(element => element.kind !== 'image');
        const blocks = texts.flatMap(element => element.text ?? []);
        const first = format?.block ?? blocks[0];
        const { style = {} } = texts[0] ?? {};
        const pressed = {
            ...Object.fromEntries([...MARKS, 'link'].map(mark => [mark, format ? Boolean(format.marks[mark]) : hasMark(blocks, mark)])),
            bullet: first?.list === 'bullet', numbered: first?.list === 'numbered',
            left: texts.length > 0 && (style.align ?? 'left') === 'left', center: style.align === 'center', right: style.align === 'right',
        };
        const values = { color: style.color, fill: style.fill, stroke: style.stroke, background: this.#slide?.background };
        for (const control of this.toolbar.querySelectorAll('[data-e-command]')) {
            const name = control.dataset.eCommand;
            if (control.hasAttribute('aria-pressed')) {
                control.setAttribute('aria-pressed', String(pressed[name]));
            } else if (name === 'block') {
                control.value = first ? styleName(first) : 'paragraph';
            } else if (name === 'size') {
                const size = String(style.fontSize ?? FONT_SIZE);
                if (![...control.options].some(option => option.value === size)) {
                    control.add(new Option(size, size));
                }
                control.value = size;
            } else if (values[name]) {
                control.value = values[name];
            }
        }
    }

    #labelOf(element) {
        if (element.kind === 'image') {
            return [this.text.image.replace('…', ''), element.image.alt].filter(Boolean).join(': ');
        }
        const name = element.kind === 'shape' ? this.text[element.style?.shape ?? 'rectangle'] : this.text.textBox;
        return [name, plainText(element.text ?? []).slice(0, 100)].filter(Boolean).join(': ');
    }

    #titleOf(slide) {
        const texts = slide.elements.map(element => element.text ?? []);
        const title = texts.flat().find(block => block.kind === 'heading' && block.text) ?? texts.flat().find(block => block.text);
        return title ? plainText([title]).slice(0, 100) : '';
    }

    // ── What the stage and the list ask for ──

    #stageHost() {
        return {
            reserve: ids => this.#reserve(ids),
            taken: id => this.live?.others.get(this.#targetOf(id)) ?? null,
            selected: () => this.#onSelected(),
            setBoxes: (boxes, join) => this.#edit([...boxes].map(([element, box]) => ({ op: 'setElement', slide: this.stage.slideId, element, box })), { join }),
            setText: (element, text, join) => this.#edit([{ op: 'setElement', slide: this.stage.slideId, element, text }], { join }),
            dropOn: (slide, ids) => this.#moveToSlide(slide, ids),
            ended: (id, height) => this.#grow(id, height),
            command: name => this.#run(name),
            files: files => this.#addFiles(files),
            tell: message => this.shell.tell(message),
            undo: () => this.#revert(() => this.live.undo()),
            redo: () => this.#revert(() => this.live.redo()),
            labelOf: element => this.#labelOf(element),
        };
    }

    #listHost() {
        return {
            open: id => this.#open(id),
            move: (id, after) => this.#moveSlide(id, after),
            command: name => this.#run(name),
            enter: () => {
                const [first] = this.stage.elements;
                first ? this.stage.select([first.id]) : this.stage.focus();
            },
            titleOf: slide => this.#titleOf(slide),
            undo: () => this.#revert(() => this.live.undo()),
            redo: () => this.#revert(() => this.live.redo()),
        };
    }

    #targetOf(id) {
        return `${this.stage.slideId}/${id}`;
    }

    /** Checks elements out as the first change to them is made. Returns false when somebody else has one. */
    #reserve(ids) {
        const targets = ids.map(id => this.#targetOf(id));
        const taken = targets.find(target => this.live.others.has(target));
        if (taken) {
            this.shell.tell(fill(this.text.takenBy, this.live.others.get(taken)));
            return false;
        }
        for (const target of targets) {
            if (this.live.hasLapsed(target)) {
                this.live.checkIn(target, { send: false });
            }
            this.#held.add(target);
            this.live.checkOut(target);
        }
        return true;
    }

    #giveBack(keeps = () => false) {
        for (const target of [...this.#held].filter(each => !keeps(each))) {
            this.#held.delete(target);
            this.live.checkIn(target);
        }
    }

    #onSelected() {
        const here = new Set([...this.stage.selection].map(id => this.#targetOf(id)));
        this.#giveBack(target => here.has(target));
        this.#drawToolbar();
    }

    #edit(operations, options = {}) {
        if (!this.live.edit(operations, { group: operations.length > 1, ...options })) {
            return false;
        }
        for (const op of operations.filter(each => each.op === 'removeElement')) {
            const target = `${op.slide}/${op.element}`;
            this.live.checkIn(target, { send: false });
            this.#held.delete(target);
        }
        this.#draw();
        return true;
    }

    #revert(step) {
        const result = step();
        if (!result) {
            return;
        }
        if (result.skipped) {
            this.shell.tell(this.text.undoSkipped);
        }
        const last = result.operations.at(-1);
        const slideId = last?.slide?.id ?? last?.slide;
        if (slideId && slideId !== this.stage.slideId && this.model.slide(slideId)) {
            this.#open(slideId);
        }
        const ids = result.operations.map(op => op.element?.id ?? op.element).filter(id => id && this.model.element(slideId, id));
        if (ids.length > 0 && !(this.stage.editing && ids.includes(this.stage.editing.id))) {
            this.stage.select(ids);
        }
    }

    /** Text that has outgrown its box gets a higher one. Undoing the text leaves the box, which does no harm. */
    #grow(id, height) {
        const element = this.model.element(this.stage.slideId, id);
        if (element?.kind === 'text' && height > element.box.height + 1 && this.live.isEditable) {
            this.#edit([{ op: 'setElement', slide: this.stage.slideId, element: id, box: tidyBox({ ...element.box, height }) }], { undoable: false });
        }
    }

    // ── Elements ──

    #insert(elements, { at = null } = {}) {
        const slide = this.#slide;
        if (!slide || elements.length === 0) {
            return false;
        }
        this.stage.endEdit();
        const { elements: there } = this.#slide;
        let placed = elements;
        if (at) {
            const bounds = boundsOfAll(elements.map(element => element.box));
            const [dx, dy] = [at[0] - bounds.x - bounds.width / 2, at[1] - bounds.y - bounds.height / 2];
            placed = elements.map(element => ({ ...element, box: tidyBox({ ...element.box, x: element.box.x + dx, y: element.box.y + dy }) }));
        }
        let after = there.at(-1)?.id ?? null;
        const operations = placed.map((element, i) => {
            const op = { op: 'insertElement', slide: slide.id, after, at: there.length + i, element };
            after = element.id;
            return op;
        });
        if (!this.#edit(operations)) {
            return false;
        }
        this.stage.select(placed.map(element => element.id));
        return true;
    }

    /** A box in the middle of the slide, a little further on when something is there already. */
    #freeBox(width, height) {
        const box = { x: (WIDTH - width) / 2, y: (HEIGHT - height) / 2, width, height };
        while (this.stage.elements.some(element => Math.abs(element.box.x - box.x) < 4 && Math.abs(element.box.y - box.y) < 4) && box.y + height < HEIGHT) {
            box.x += 16;
            box.y += 16;
        }
        return tidyBox(box);
    }

    #insertText(blocks, { at = null, edit = false, width = 480 } = {}) {
        const element = { id: randomId(), kind: 'text', box: this.#freeBox(width, 60), text: blocks };
        element.box = this.#freeBox(width, Math.max(40, this.stage.heightOf(element)));
        if (this.#insert([element], { at }) && edit) {
            this.stage.edit(element.id);
        }
    }

    #insertShape(shape) {
        const isLine = shape === 'line' || shape === 'arrow';
        const style = isLine ? { shape, stroke: FILL, strokeWidth: 4 } : { shape, fill: FILL, color: '#ffffff', align: 'center', vertical: 'middle' };
        this.#insert([{ id: randomId(), kind: 'shape', box: this.#freeBox(isLine ? 280 : 220, isLine ? 24 : 140), style }]);
    }

    #restyle(changes, matches = () => true) {
        const operations = this.stage.selected.filter(matches).map(element => {
            const next = { ...element.style, ...(typeof changes === 'function' ? changes(element) : changes) };
            const style = Object.fromEntries(Object.entries(next).filter(([, value]) => value !== undefined));
            return { op: 'setElement', slide: this.stage.slideId, element: element.id, style };
        });
        this.#editSelected(operations);
    }

    #editSelected(operations) {
        if (operations.length === 0) {
            this.shell.tell(this.text.selectSomething);
        } else if (this.#reserve(operations.map(op => op.element))) {
            this.#edit(operations);
        }
    }

    /** Pasted paragraphs can have an alignment of their own, which would win over the element's. */
    #align(align) {
        const operations = this.stage.selected.filter(isWritable).map(element => {
            const own = element.text?.some(block => block.align);
            return {
                op: 'setElement', slide: this.stage.slideId, element: element.id, style: { ...element.style, align },
                ...(own ? { text: element.text.map(({ align: _, ...block }) => block) } : {}),
            };
        });
        this.#editSelected(operations);
    }

    #arrange(command) {
        const { slideId, elements, selection } = this.stage;
        const chosen = elements.filter(element => selection.has(element.id));
        const rest = elements.filter(element => !selection.has(element.id));
        if (chosen.length === 0) {
            this.shell.tell(this.text.selectSomething);
            return;
        }
        const below = { bringToFront: rest.length, sendToBack: 0 }[command]
            ?? (command === 'bringForward' ? rest.filter(element => elements.indexOf(element) < elements.indexOf(chosen.at(-1))).length + 1 : rest.filter(element => elements.indexOf(element) < elements.indexOf(chosen[0])).length - 1);
        const index = Math.min(Math.max(below, 0), rest.length);
        let after = rest[index - 1]?.id ?? null;
        const order = rest.toSpliced(index, 0, ...chosen);
        if (order.every((element, i) => element === elements[i])) {
            return;
        }
        this.#edit(chosen.map((element, i) => {
            const op = { op: 'moveElement', slide: slideId, element: element.id, after, at: index + i };
            after = element.id;
            return op;
        }));
    }

    #deleteSelected() {
        const { slideId, selected } = this.stage;
        const ids = selected.map(element => element.id);
        if (ids.length > 0 && this.#reserve(ids)) {
            this.stage.endEdit();
            this.#edit(ids.map(element => ({ op: 'removeElement', slide: slideId, element })));
            this.stage.select([]);
        }
    }

    #moveToSlide(slideId, ids) {
        const from = this.stage.slideId;
        const there = this.model.slide(slideId).elements;
        let after = there.at(-1)?.id ?? null;
        const operations = ids.flatMap((id, i) => {
            const element = copyOf(this.model.element(from, id));
            const op = { op: 'insertElement', slide: slideId, after, at: there.length + i, element };
            after = element.id;
            return [op, { op: 'removeElement', slide: from, element: id }];
        });
        this.#edit(operations);
    }

    // ── Slides ──

    #insertSlides(slides) {
        const at = this.model.slides.indexOf(this.#slide) + 1;
        let after = this.#slide?.id ?? null;
        const operations = slides.map((slide, i) => {
            const op = { op: 'insertSlide', after, at: at + i, slide };
            after = slide.id;
            return op;
        });
        if (operations.length > 0 && this.#edit(operations)) {
            this.#open(slides[0].id);
        }
    }

    #newSlide() {
        this.#insertSlides([{
            id: randomId(),
            elements: [
                { id: randomId(), kind: 'text', box: { x: 60, y: 40, width: 840, height: 80, rotation: 0 }, text: [newBlock('heading', { level: 1 })] },
                { id: randomId(), kind: 'text', box: { x: 60, y: 140, width: 840, height: 340, rotation: 0 }, text: [newBlock('listItem')] },
            ],
        }]);
    }

    #deleteSlide() {
        const { slides } = this.model;
        if (slides.length < 2) {
            this.shell.tell(this.text.lastSlide);
            return;
        }
        const at = slides.indexOf(this.#slide);
        const next = slides[at + 1] ?? slides[at - 1];
        const gone = this.#slide.id;
        this.stage.endEdit();
        this.#giveBack();
        if (this.#edit([{ op: 'removeSlide', slide: gone }])) {
            this.#open(next.id);
        }
    }

    #moveSlide(id, after) {
        const { slides } = this.model;
        const from = slides.findIndex(slide => slide.id === id);
        if (from < 0 || after === id || after === (slides[from - 1]?.id ?? null)) {
            return;
        }
        const others = slides.filter(slide => slide.id !== id);
        this.#edit([{ op: 'moveSlide', slide: id, after, at: others.findIndex(slide => slide.id === after) + 1 }]);
    }

    #moveSlideBy(by) {
        const { slides } = this.model;
        const at = slides.indexOf(this.#slide);
        if (by < 0 ? at > 0 : at < slides.length - 1) {
            this.#moveSlide(slides[at].id, (by < 0 ? slides[at - 2] : slides[at + 1])?.id ?? null);
        }
    }

    // ── Commands ──

    #run(command, value) {
        if (command === 'present') {
            this.#present();
            return;
        }
        if (!this.live.isEditable) {
            return;
        }
        const { stage } = this;
        const { editing } = stage;
        const commands = {
            undo: () => this.#revert(() => this.live.undo()),
            redo: () => this.#revert(() => this.live.redo()),
            newSlide: () => this.#newSlide(),
            duplicateSlide: () => this.#slide && this.#insertSlides([{ ...this.#slide, id: randomId() }]),
            deleteSlide: () => this.#deleteSlide(),
            moveSlideUp: () => this.#moveSlideBy(-1),
            moveSlideDown: () => this.#moveSlideBy(1),
            delete: () => this.#deleteSelected(),
            duplicate: () => this.#insert(stage.selected.map(element => ({ ...copyOf(element), box: tidyBox({ ...element.box, x: element.box.x + 16, y: element.box.y + 16 }) }))),
            left: () => this.#align('left'),
            center: () => this.#align('center'),
            right: () => this.#align('right'),
            size: () => this.#restyle({ fontSize: Number(value) }, isWritable),
            color: () => this.#restyle({ color: value }, isWritable),
            fill: () => this.#restyle({ fill: value }, isShape),
            stroke: () => this.#restyle(({ style }) => ({ stroke: value, strokeWidth: style?.strokeWidth || 2 }), isShape),
            background: () => this.#slide && this.#edit([{ op: 'setSlide', slide: stage.slideId, background: value }]),
            link: () => void this.#link(),
        };
        if (commands[command]) {
            commands[command]();
        } else if (editing) {
            editing.surface.focus();
            command === 'block' ? editing.surface.change(BLOCK_STYLES[value])
                : command === 'bullet' || command === 'numbered' ? editing.surface.toggleList(command)
                : editing.surface.toggle(command);
        } else {
            this.#editSelected(stage.selected.filter(element => element.text).map(element => ({
                op: 'setElement', slide: stage.slideId, element: element.id, text: changeText(element.text, command, value),
            })));
        }
    }

    async #link() {
        const { stage } = this;
        if (!stage.editing && stage.selected.length === 1) {
            stage.edit(stage.selected[0].id, { all: true });
        }
        const { surface } = stage.editing ?? {};
        if (!surface) {
            this.shell.tell(this.text.selectSomething);
            return;
        }
        const { range } = surface;
        const typed = await ask({
            title: this.text.linkAddress,
            value: surface.format.marks.link ?? '',
            inputClass: this.classes.input,
            confirm: this.text.apply,
            check: url => url.trim() === '' || toLink(url) ? null : this.text.linkNotAllowed,
        });
        // Someone else can have taken the element, or removed it, while the address was typed.
        if (stage.editing?.surface !== surface) {
            return;
        }
        surface.range = range;
        surface.focus();
        if (typed !== null) {
            surface.link(typed.trim() ? toLink(typed) : null);
        }
    }

    #openMenu(anchorElement, name) {
        const { text } = this;
        const { surface } = this.stage.editing ?? {};
        const command = (label, id = label) => [text[label], () => this.#run(id)];
        const image = this.stage.selected.length === 1 && this.stage.selected[0].kind === 'image' ? this.stage.selected[0] : null;
        const menus = {
            slide: [
                [command('newSlide'), command('duplicateSlide'), command('deleteSlide')],
                [command('moveSlideUp'), command('moveSlideDown')],
                [[text.resetBackground, () => this.#slide && this.#edit([{ op: 'setSlide', slide: this.stage.slideId, background: '' }])]],
                [[text.open, () => chooseFile('.json,application/json', file => this.#import(file))], [text.exportNative, () => this.#export()]],
            ],
            insert: [
                [[text.textBox, () => this.#insertText([newBlock()], { edit: true })], [text.image, () => this.#chooseImage()], [text.insertTable, () => this.#insertText([newTable()], { edit: true, width: 640 })]],
                ['rectangle', 'rounded', 'ellipse', 'triangle', 'line', 'arrow'].map(shape => [text[shape], () => this.#insertShape(shape)]),
            ],
            arrange: [
                ['bringForward', 'sendBackward', 'bringToFront', 'sendToBack'].map(each => [text[each], () => this.#arrange(each)]),
                [['textTop', 'top'], ['textMiddle', 'middle'], ['textBottom', 'bottom']].map(([label, vertical]) => [text[label], () => this.#restyle({ vertical }, isWritable)]),
                [[text.noFill, () => this.#restyle({ fill: undefined }, isShape)], [text.noOutline, () => this.#restyle({ stroke: undefined, strokeWidth: undefined }, isShape)]],
                [[text.alignMiddle, () => this.#center()], command('duplicate'), command('delete'), ...(image ? [[text.imageDescription, () => this.#describeImage(image)]] : [])],
            ],
            table: TABLE_COMMANDS.map(group => group.map(each => [text[each], () => (surface && changeTable(surface, each)) || this.shell.tell(text.notInTable)])),
        };
        this.menu?.remove();
        this.menu = openMenu(this.root, anchorElement, menus[name].map(group => group.map(([label, run]) => [label, () => {
            surface && surface === this.stage.editing?.surface ? surface.focus() : this.stage.focus();
            run();
        }])), this.classes);
    }

    #center() {
        const { selected, slideId } = this.stage;
        if (selected.length === 0) {
            this.shell.tell(this.text.selectSomething);
            return;
        }
        const bounds = boundsOfAll(selected.map(element => element.box));
        const [dx, dy] = [(WIDTH - bounds.width) / 2 - bounds.x, (HEIGHT - bounds.height) / 2 - bounds.y];
        this.#editSelected(selected.map(({ id, box }) => ({ op: 'setElement', slide: slideId, element: id, box: tidyBox({ ...box, x: box.x + dx, y: box.y + dy }) })));
    }

    #present() {
        this.stage.endEdit();
        if (this.model.slides.length === 0 || this.#shown) {
            return;
        }
        const opener = document.activeElement;
        this.#shown = new SlideShow({
            model: this.model, classes: this.classes, text: this.text, from: this.stage.slideId,
            label: this.root.getAttribute('aria-label') ?? this.text.presentation,
            onClose: id => {
                this.#shown = null;
                this.#open(id);
                opener?.focus();
            },
        });
    }

    // ── Images ──

    #canAddImages() {
        const problem = !this.root.hasAttribute('data-e-images') ? this.text.noImages : this.preview ? strings().staticPreviewNeedsServer : null;
        problem && this.shell.tell(problem);
        return problem === null;
    }

    #chooseImage() {
        if (this.#canAddImages()) {
            chooseFile(IMAGE_TYPES, file => this.#addFiles([file]));
        }
    }

    #addFiles(files, at = null) {
        const images = imagesIn(files);
        if (images.length > 0) {
            if (this.#canAddImages()) {
                void this.#upload(images, at);
            }
            return true;
        }
        const deck = files.find(file => /\.json$/i.test(file.name));
        if (deck) {
            void this.#import(deck);
        } else {
            this.shell.tell(fill(this.text.fileNotRead, files[0].name));
        }
        return deck !== undefined;
    }

    async #upload(files, at) {
        for (const file of files) {
            const { image, error } = await uploadImage(this.form, this.root.dataset.eDocument, file);
            if (!image) {
                this.shell.tell(error ?? this.text.imageFailed);
                return;
            }
            await this.#insertImage(image, at);
        }
    }

    async #insertImage(image, at = null) {
        const { width, height } = await sizeOf(image.source);
        const scale = Math.min(1, WIDTH * 0.6 / width, HEIGHT * 0.7 / height);
        this.#insert([{ id: randomId(), kind: 'image', box: this.#freeBox(Math.max(1, width * scale), Math.max(1, height * scale)), image }], { at });
    }

    async #describeImage({ id, image }) {
        const { slideId } = this.stage;
        const alt = await ask({ title: this.text.imageDescription, value: image.alt ?? '', inputClass: this.classes.input, confirm: this.text.apply });
        const current = this.model.element(slideId, id);
        this.stage.focus();
        if (alt !== null && current && this.stage.slideId === slideId && this.#reserve([id])) {
            this.#edit([{ op: 'setElement', slide: slideId, element: id, image: { ...current.image, alt: alt.slice(0, 1000) || undefined } }]);
        }
    }

    // ── Clipboard, dropping and files ──

    #copy(event, target, cut) {
        const { selected } = this.stage;
        const ofSlide = this.list.element.contains(target);
        if (!ofSlide && selected.length === 0) {
            return;
        }
        event.preventDefault();
        write(event.clipboardData, ofSlide ? { slides: [this.#slide] } : { elements: selected });
        if (cut && this.live.isEditable) {
            ofSlide ? this.#deleteSlide() : this.#deleteSelected();
        }
    }

    #take(content, at = null) {
        if (!content || !this.live.isEditable) {
            return;
        }
        const { slides, elements, files, blocks } = content;
        if (slides) {
            this.#insertSlides(slides);
        } else if (elements) {
            // A copy on the slide it came from is moved a little, so it can be seen that there are two.
            const covers = elements.some(({ box }) => this.stage.elements.some(there => there.box.x === box.x && there.box.y === box.y));
            this.#insert(elements.map(element => covers && !at ? { ...element, box: tidyBox({ ...element.box, x: element.box.x + 16, y: element.box.y + 16 }) } : element), { at });
        } else if (files) {
            this.#addFiles(files, at);
        } else {
            const texts = blocks.filter(block => block.kind !== 'image');
            if (texts.length > 0) {
                this.#insertText(texts.slice(0, 200), { at, width: texts.some(block => block.kind === 'table') ? 800 : 480 });
            }
            for (const { image } of blocks.filter(block => block.kind === 'image' && isImage(block.image.source))) {
                void this.#insertImage(image);
            }
        }
    }

    async #import(file) {
        if (file.size > MAX_FILE) {
            this.shell.tell(fill(this.text.fileTooBig, file.name));
            return;
        }
        let slides = [];
        try {
            const raw = JSON.parse(await file.text());
            slides = raw?.format === FORMAT ? cleanSlides(raw.slides) : [];
        } catch {
            // Not a file of ours, which an empty list already says.
        }
        if (slides.length === 0) {
            this.shell.tell(fill(this.text.fileNotRead, file.name));
            return;
        }
        this.#insertSlides(slides);
    }

    #export() {
        download(`${this.root.getAttribute('aria-label') || 'presentation'}.slides.json`, [JSON.stringify({ format: FORMAT, version: 1, slides: this.model.slides })], 'application/json');
    }

    // ── Printing ──

    /** The page's own slides are as old as the page, so the ones printed are drawn when printing starts. */
    #drawPages() {
        const pages = slot(this.root, 'static');
        pages.replaceChildren(...this.model.slides.map((slide, i, { length }) => {
            const page = document.createElement('section');
            page.dataset.eSlidePage = '';
            page.setAttribute('aria-label', fill(this.text.slideNumber, i + 1, length));
            page.append(renderSlide(slide, this.classes));
            if (slide.notes) {
                const notes = document.createElement('p');
                notes.className = this.classes.printedNotes ?? '';
                notes.textContent = slide.notes;
                page.append(notes);
            }
            return page;
        }));
    }

    // ── Events ──

    #listen() {
        const { signal } = this.#abort;
        const on = (target, type, handler) => target.addEventListener(type, handler, { signal });
        const isText = target => target.closest('input, textarea, select, [contenteditable="true"]');
        on(this.toolbar, 'mousedown', event => event.target.closest('button') && event.preventDefault());
        on(this.toolbar, 'click', event => {
            const command = event.target.closest('button[data-e-command]');
            const menu = event.target.closest('[data-e-menu-button]');
            if (command) {
                this.#run(command.dataset.eCommand);
            } else if (menu) {
                this.#openMenu(menu, menu.dataset.eMenuButton);
            }
        });
        on(this.toolbar, 'change', event => event.target.matches('[data-e-command]') && this.#run(event.target.dataset.eCommand, event.target.value));
        toolbarKeys(this.toolbar, signal);
        on(this.notes, 'input', () => {
            const slide = this.stage.slideId;
            if (this.#slide && !this.#edit([{ op: 'setSlide', slide, notes: this.notes.value }], { join: `notes ${slide}` })) {
                this.notes.value = this.#slide.notes ?? '';
            }
        });
        onClipboard(this.root, 'copy', (event, target) => isText(target) || this.#copy(event, target, false), signal);
        onClipboard(this.root, 'cut', (event, target) => isText(target) || this.#copy(event, target, true), signal);
        onClipboard(this.root, 'paste', (event, target) => {
            if (!isText(target)) {
                event.preventDefault();
                this.#take(read(event.clipboardData));
            }
        }, signal);
        on(this.stage.element, 'dragover', event => this.live.isEditable && event.preventDefault());
        on(this.stage.element, 'drop', event => {
            if (!event.defaultPrevented) {
                event.preventDefault();
                this.#take(read(event.dataTransfer), this.stage.toSlide(event.clientX, event.clientY));
            }
        });
        on(this.root, 'focusout', event => {
            // An element that is drawn again loses the focus for a moment, so where it ends up is what counts.
            if (!this.root.contains(event.relatedTarget)) {
                setTimeout(() => this.root.contains(document.activeElement) || this.#giveBack());
            }
        });
        on(window, 'beforeprint', () => this.#loaded && this.#drawPages());
    }
}

function partsOf(target) {
    const [slide, element] = target.split('/');
    return { slide, element };
}

function unitsOf(slides) {
    return slides.flatMap(slide => [`${slide.id}//background`, `${slide.id}//notes`,
        ...slide.elements.flatMap(element => ['box', 'text', 'style', 'image'].map(property => `${slide.id}/${element.id}/${property}`))]);
}

function isWritable(element) {
    return element.kind !== 'image';
}

function isShape(element) {
    return element.kind === 'shape';
}

/** An image's own size. One that can't be loaded gets a size all the same, so it can be seen that it's there. */
async function sizeOf(source) {
    const image = new Image();
    image.src = source;
    await image.decode().catch(() => {});
    return { width: image.naturalWidth || 320, height: image.naturalHeight || 240 };
}
