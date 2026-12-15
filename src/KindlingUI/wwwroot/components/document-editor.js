import { actionForm, sendAction } from '../core/action.js';
import { DocumentShell, download, fill } from '../core/document-shell.js';
import { slot, strings } from '../core/dom.js';
import { ask, chooseFile, openMenu } from '../core/editor-ui.js';
import { LiveDocument } from '../core/live-document.js';
import { BlockModel, isText, newBlock } from '../core/text/block-model.js';
import { fromHtml, plainText } from '../core/text/html.js';
import { fromMarkdown, toMarkdown } from '../core/text/markdown.js';
import { plain } from '../core/text/runs.js';
import { at, TextSurface } from '../core/text/surface.js';
import { toLink } from '../core/text/url.js';

const MAX_FILE = 10 * 1024 * 1024;
const UPLOAD_TIMEOUT = 30000;
const IMAGE_TYPES = 'image/png,image/jpeg,image/gif,image/webp,image/avif';
const BLOCK_STYLES = {
    paragraph: { kind: 'paragraph' },
    heading1: { kind: 'heading', level: 1 },
    heading2: { kind: 'heading', level: 2 },
    heading3: { kind: 'heading', level: 3 },
    quote: { kind: 'quote' },
    code: { kind: 'code' },
};

export function init(root) {
    return new DocumentEditor(root);
}

class DocumentEditor {
    #abort = new AbortController();
    #held = new Set();
    #handle = null;
    #loaded = false;

    constructor(root) {
        this.root = root;
        this.text = JSON.parse(root.dataset.kText);
        this.classes = JSON.parse(root.dataset.kClasses);
        this.form = actionForm(root);
        this.readOnly = root.hasAttribute('data-k-readonly');
        this.preview = document.querySelector('[data-k-static-preview]') !== null;
        this.page = slot(root, 'page');
        this.toolbar = slot(root, 'toolbar');
        this.shell = new DocumentShell(root, { text: this.text, buttonClass: this.classes.button, readOnly: this.readOnly });

        const embedded = slot(root, 'data').textContent;
        const data = embedded ? JSON.parse(embedded) : { revision: 0, blocks: [] };
        this.model = new BlockModel(data.blocks);
        this.surface = new TextSurface(slot(root, 'surface'), { model: this.model, classes: this.classes.text, text: this.text, host: this.#host() });
        this.surface.element.setAttribute('aria-label', root.getAttribute('aria-label') ?? '');
        this.live = new LiveDocument({
            form: this.form,
            documentId: root.dataset.kDocument,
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
            void this.#reload();
        }
    }

    update() {
        if (!this.#loaded) {
            return;
        }
        this.surface.element.hidden = false;
        slot(this.root, 'static').hidden = true;
        if (this.toolbar) {
            this.toolbar.hidden = false;
        }
        this.shell.status.hidden = false;
        this.page.removeAttribute('tabindex');
    }

    dispose() {
        this.live.dispose();
        this.surface.dispose();
        this.#abort.abort();
        this.menu?.remove();
        this.#handle?.remove();
    }

    #show() {
        this.#loaded = true;
        this.#onEditable();
        this.update();
    }

    // ── Saving ──

    // A block is one unit. The slash keeps one block's id from being the start of another's.
    #tool() {
        const { model } = this;
        return {
            merge,
            read: key => model.get(key.slice(0, -1)),
            write: (_, block) => block && model.set(block),
            explode: op => op.op === 'setBlock' ? [{ key: `${op.block.id}/`, value: op.block, item: 0 }] : null,
            implode: units => units.filter(({ value }) => value).map(({ value }) => ({ op: 'setBlock', block: value })),
            invert: op => model.invert(op),
            prefixes: op => op.op === 'removeBlock' ? [`${op.id}/`] : [],
            apply: op => model.apply(op),
            checkOut: id => ({ op: 'checkout', id }),
            checkIn: id => ({ op: 'checkin', id }),
            targetOf: op => op.id,
            reload: () => this.#reload(),
            changed: () => this.surface.sync(),
            state: (name, message) => this.shell.state(name, message),
            editable: () => this.#onEditable(),
            checkouts: () => this.surface.drawTaken(),
            taken: (id, by) => {
                this.#held.delete(id);
                this.shell.tell(fill(this.text.takenBy, by ?? this.text.someone));
                this.surface.drawTaken();
            },
            lost: items => this.shell.listLost(items.map(item => this.#describeLost(item))),
            refused: message => this.shell.refuse(message, () => this.#export()),
        };
    }

    #describeLost({ value, op, why }) {
        const block = value ?? op.block ?? this.model.get(op.id);
        return { name: op?.op === 'moveBlock' ? this.text.moved : '', content: block ? plainText([block]).slice(0, 500) : '', why };
    }

    async #reload() {
        const data = await this.live.request('load', {});
        if (!data?.content || this.live.hasUnsavedStructure) {
            setTimeout(() => this.#abort.signal.aborted || this.#reload(), 1000);
            return;
        }
        this.model.adopt(data.content.blocks);
        for (const block of data.content.blocks) {
            // What isn't saved yet stays as it was typed.
            if (this.live.hasUnsaved(`${block.id}/`)) {
                this.model.set(this.live.settleRead(`${block.id}/`, block));
            }
        }
        this.surface.sync();
        if (!this.#loaded) {
            this.#show();
        }
    }

    #onEditable() {
        const on = this.#loaded && this.live.isEditable;
        const had = this.surface.hasFocus;
        this.surface.editable = on;
        if (on && had) {
            this.surface.focus();
        }
        this.root.toggleAttribute('data-paused', this.#loaded && !on && !this.readOnly);
        for (const control of this.toolbar?.querySelectorAll('button, select') ?? []) {
            control.disabled = !on;
        }
    }

    // ── What the surface asks for ──

    #host() {
        return {
            taken: id => this.live?.others.get(id) ?? null,
            tell: message => this.shell.tell(message),
            commit: (operations, { join = null } = {}) => this.#commit(operations, join),
            reserve: ids => this.#reserve(ids),
            moved: () => this.#onMoved(),
            files: files => this.#addFiles(files),
            undo: () => this.#revert(() => this.live.undo()),
            redo: () => this.#revert(() => this.live.redo()),
        };
    }

    /**
     * The block being written in is checked out as the first change is made, without waiting. A change that reaches
     * into others waits until the server has given it all of them.
     */
    #reserve(ids) {
        const taken = ids.find(id => this.live.others.has(id));
        if (taken) {
            this.shell.tell(fill(this.text.takenBy, this.live.others.get(taken)));
            return Promise.resolve(false);
        }
        for (const id of ids) {
            if (this.live.hasLapsed(id)) {
                this.live.checkIn(id, { send: false });
                this.#held.delete(id);
            }
        }
        if (ids.length < 2 || ids.every(id => this.#held.has(id))) {
            ids.forEach(id => {
                this.#held.add(id);
                this.live.checkOut(id);
            });
            return null;
        }
        return this.live.checkOutAll(ids).then(refused => {
            if (refused.length > 0) {
                const by = refused.map(id => this.live.others.get(id)).find(Boolean);
                this.shell.tell(by ? fill(this.text.takenBy, by) : this.text.notSaved);
                return false;
            }
            ids.forEach(id => this.#held.add(id));
            return true;
        });
    }

    #commit(operations, join) {
        const structural = operations.filter(op => op.op !== 'setBlock');
        const created = operations.filter(op => op.op === 'insertBlock').map(op => op.block.id);
        if (!this.live.edit(operations, { group: operations.length > 1, join })) {
            return false;
        }
        for (const { id } of structural.filter(op => op.op === 'removeBlock')) {
            this.live.checkIn(id, { send: false });
            this.#held.delete(id);
        }
        // Enter goes on in the new paragraph, so it is taken along with being made.
        if (created.length === 1 && operations.length === 2) {
            this.#held.add(created[0]);
            this.live.checkOut(created[0], { delay: 0 });
        }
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
        this.surface.sync();
        const last = result.operations.findLast(op => op.block && this.model.get(op.block.id));
        if (last) {
            this.surface.select(at(last.block.id, isText(last.block) ? Infinity : 1));
            this.surface.scrollToCaret();
        }
    }

    #onMoved() {
        const here = new Set(this.surface.range ? [this.surface.range.focus.id, this.surface.range.anchor.id] : []);
        this.#giveBack(id => !here.has(id));
        this.#drawToolbar();
        if (this.surface.range) {
            this.#placeHandle(this.surface.range.focus.id);
        }
    }

    #giveBack(matches) {
        for (const id of [...this.#held].filter(matches)) {
            this.#held.delete(id);
            this.live.checkIn(id);
        }
    }

    // ── Toolbar ──

    #drawToolbar() {
        if (!this.toolbar || !this.surface.range) {
            return;
        }
        const { block, marks } = this.surface.format;
        const list = block.kind === 'listItem' ? block.list : null;
        for (const control of this.toolbar.querySelectorAll('[data-k-command]')) {
            const name = control.dataset.kCommand;
            if (name === 'block') {
                control.value = block.kind === 'heading' ? `heading${Math.min(block.level, 3)}` : BLOCK_STYLES[block.kind] ? block.kind : 'paragraph';
            } else if (control.hasAttribute('aria-pressed')) {
                control.setAttribute('aria-pressed', String(Boolean(marks[name]) || list === name));
            }
        }
    }

    #run(command, value) {
        const { surface } = this;
        surface.range ??= { anchor: surface.startPoint(), focus: surface.startPoint() };
        surface.focus();
        switch (command) {
            case 'undo': this.#revert(() => this.live.undo()); break;
            case 'redo': this.#revert(() => this.live.redo()); break;
            case 'block': surface.change(BLOCK_STYLES[value]); break;
            case 'bullet': case 'numbered': case 'check': surface.toggleList(command); break;
            case 'indent': surface.indent(1); break;
            case 'outdent': surface.indent(-1); break;
            case 'link': void this.#link(); break;
            default: surface.toggle(command);
        }
    }

    async #link() {
        const { surface } = this;
        const { range } = surface;
        const current = surface.format.marks.link ?? '';
        const typed = await ask({
            title: this.text.linkAddress,
            value: current,
            inputClass: this.classes.input,
            confirm: this.text.apply,
            check: url => url.trim() === '' || toLink(url) ? null : this.text.linkNotAllowed,
        });
        surface.range = range;
        surface.focus();
        if (typed !== null) {
            surface.link(typed.trim() ? toLink(typed) : null);
        }
    }

    #openMenu(anchorElement, name) {
        const { surface, text } = this;
        surface.range ??= { anchor: surface.startPoint(), focus: surface.startPoint() };
        const menus = {
            insert: [
                [[text.image, () => this.#chooseImage()], [text.insertTable, () => this.#insertTable()], [text.divider, () => surface.insert([newBlock('divider')])]],
                this.#blockCommands(),
            ],
            table: [
                ['insertRowAbove', 'insertRowBelow', 'insertColumnLeft', 'insertColumnRight'].map(command => [text[command], () => this.#changeTable(command)]),
                ['deleteRows', 'deleteColumns', 'headerRow', 'deleteTable'].map(command => [text[command], () => this.#changeTable(command)]),
            ],
            file: [
                [[text.open, () => chooseFile('.md,.markdown,.txt,.html,.htm,text/markdown,text/plain,text/html', file => this.#import(file))]],
                [[text.exportMarkdown, () => this.#export()]],
            ],
            block: [this.#blockCommands(), [[text.delete, () => this.#deleteSelected()]]],
        };
        this.menu?.remove();
        this.menu = openMenu(this.root, anchorElement, menus[name].map(group => group.map(([label, run]) => [label, () => {
            surface.focus();
            run();
        }])), this.classes);
    }

    #blockCommands() {
        const { surface, text } = this;
        const { block } = surface.format;
        return [
            [text.moveUp, () => surface.move(surface.selectedIds, -1)],
            [text.moveDown, () => surface.move(surface.selectedIds, 1)],
            ...(block.kind === 'image' ? [[text.imageDescription, () => this.#describeImage(block.id)]] : []),
        ];
    }

    #deleteSelected() {
        const ids = this.surface.selectedIds;
        this.surface.run(draft => {
            const before = draft.at(draft.indexOf(ids[0]) - 1);
            const after = draft.at(draft.indexOf(ids.at(-1)) + 1);
            ids.forEach(id => draft.remove(id));
            return after ? at(after.id, 0) : before && at(before.id, Infinity);
        });
    }

    // ── Tables ──

    #insertTable() {
        this.surface.insert([newBlock('table', { table: { header: true, rows: Array.from({ length: 3 }, () => [[], [], []]) } })]);
    }

    #changeTable(command) {
        const { id, cell } = this.surface.range.focus;
        const block = this.model.get(id);
        if (block?.kind !== 'table') {
            this.shell.tell(this.text.notInTable);
            return;
        }
        const [r, c] = cell ?? [block.table.rows.length - 1, block.table.rows[0].length - 1];
        this.surface.run(draft => {
            const { table } = draft.get(id);
            const { rows, header } = table;
            const set = next => draft.set({ ...block, table: { ...table, ...next } });
            const go = (row, column) => ({ id, cell: [Math.max(0, row), Math.max(0, column)], offset: 0 });
            const addRow = index => set({ rows: rows.toSpliced(index, 0, rows[0].map(() => [])) });
            const addColumn = index => set({ rows: rows.map(row => row.toSpliced(index, 0, [])) });
            const isFull = /Row/.test(command) ? rows.length >= 200 : rows[0].length >= 30;
            switch (command) {
                case 'insertRowAbove': return isFull ? undefined : (addRow(r), go(r, c));
                case 'insertRowBelow': return isFull ? undefined : (addRow(r + 1), go(r + 1, c));
                case 'insertColumnLeft': return isFull ? undefined : (addColumn(c), go(r, c));
                case 'insertColumnRight': return isFull ? undefined : (addColumn(c + 1), go(r, c + 1));
                case 'headerRow': set({ header: header ? undefined : true }); return this.surface.range;
                case 'deleteRows': if (rows.length > 1) { set({ rows: rows.toSpliced(r, 1) }); return go(Math.min(r, rows.length - 2), c); } break;
                case 'deleteColumns': if (rows[0].length > 1) { set({ rows: rows.map(row => row.toSpliced(c, 1)) }); return go(r, Math.min(c, rows[0].length - 2)); } break;
            }
            const { id: next } = draft.insertAfter(id, newBlock());
            draft.remove(id);
            return at(next, 0);
        });
    }

    // ── Images ──

    #chooseImage() {
        if (!this.root.hasAttribute('data-k-images')) {
            this.shell.tell(this.text.noImages);
            return;
        }
        chooseFile(IMAGE_TYPES, file => this.#addFiles([file]));
    }

    #addFiles(files) {
        const images = files.filter(file => IMAGE_TYPES.split(',').includes(file.type));
        if (images.length === 0) {
            const document = files.find(file => /\.(md|markdown|txt|html?)$/i.test(file.name));
            if (document) {
                void this.#import(document);
            }
            return document !== undefined;
        }
        if (!this.root.hasAttribute('data-k-images')) {
            this.shell.tell(this.text.noImages);
        } else if (this.preview) {
            this.shell.tell(strings().staticPreviewNeedsServer);
        } else {
            void this.#upload(images);
        }
        return true;
    }

    async #upload(images) {
        for (const image of images) {
            const result = await sendAction(this.form, { 'k.action': 'image', 'k.doc': this.root.dataset.kDocument }, { quiet: true, files: [['k.image', image]], timeout: UPLOAD_TIMEOUT, followRedirect: false, recoverToken: true });
            if (!result.ok || !result.data?.source) {
                this.shell.tell(result.error ?? this.text.imageFailed);
                return;
            }
            this.surface.insert([newBlock('image', { image: { source: result.data.source, alt: image.name.replace(/\.\w+$/, '') } })]);
        }
    }

    async #describeImage(id) {
        const { image } = this.model.get(id);
        const alt = await ask({ title: this.text.imageDescription, value: image.alt ?? '', inputClass: this.classes.input, confirm: this.text.apply });
        this.surface.focus();
        if (alt !== null) {
            this.surface.run(draft => {
                const block = draft.get(id);
                if (block) {
                    draft.set({ ...block, image: { ...block.image, alt: alt.slice(0, 1000) || undefined } });
                }
            });
        }
    }

    // ── Files ──

    async #import(file) {
        if (file.size > MAX_FILE) {
            this.shell.tell(fill(this.text.fileTooBig, file.name));
            return;
        }
        const text = await file.text();
        const blocks = /\.html?$/i.test(file.name) ? fromHtml(text)
            : /\.txt$/i.test(file.name) ? text.replace(/\r\n?/g, '\n').split('\n').map(line => newBlock('paragraph', { text: plain(line) }))
            : fromMarkdown(text);
        if (blocks.length === 0) {
            this.shell.tell(fill(this.text.fileNotRead, file.name));
            return;
        }
        this.surface.range ??= { anchor: this.surface.startPoint(), focus: this.surface.startPoint() };
        this.surface.insert(blocks);
    }

    #export() {
        download(`${this.root.getAttribute('aria-label') || 'document'}.md`, [toMarkdown(this.model.blocks)], 'text/markdown');
    }

    // ── The handle beside a block ──

    #placeHandle(id) {
        const element = this.surface.elementOf(id);
        if (!this.#handle || !element || !this.surface.editable || element.dataset.taken) {
            this.#handle && (this.#handle.hidden = true);
            return;
        }
        this.#handle.hidden = false;
        this.#handle.dataset.kFor = id;
        const page = this.page.getBoundingClientRect();
        const block = element.getBoundingClientRect();
        this.#handle.style.top = `${block.top - page.top + this.page.scrollTop}px`;
        this.#handle.style.left = `${Math.max(0, this.surface.element.getBoundingClientRect().left - page.left + 4)}px`;
    }

    #makeHandle() {
        const handle = document.createElement('button');
        handle.type = 'button';
        handle.tabIndex = -1;
        handle.className = this.classes.handle ?? '';
        handle.dataset.kDocumentHandle = '';
        handle.setAttribute('aria-label', this.text.moveHandle);
        handle.title = this.text.moveHandle;
        handle.textContent = '⠿';
        handle.hidden = true;
        this.surface.element.after(handle);
        this.#handle = handle;

        let drag = null;
        const line = document.createElement('div');
        line.dataset.kDocumentDrop = '';
        handle.addEventListener('pointerdown', event => {
            event.preventDefault();
            handle.setPointerCapture(event.pointerId);
            drag = { y: event.clientY, id: handle.dataset.kFor, moved: false, after: undefined };
        });
        handle.addEventListener('pointermove', event => {
            if (!drag || (!drag.moved && Math.abs(event.clientY - drag.y) < 4)) {
                return;
            }
            drag.moved = true;
            drag.after = this.#dropAt(event.clientY, line);
        });
        handle.addEventListener('pointerup', () => {
            const { moved, id, after } = drag ?? {};
            drag = null;
            line.remove();
            if (!id || !this.model.get(id)) {
                return;
            }
            this.surface.focus();
            if (!moved) {
                this.surface.select(isText(this.model.get(id)) ? at(id, 0) : { anchor: at(id, 0), focus: at(id, 1) });
                this.#openMenu(handle, 'block');
                return;
            }
            const before = this.model.blocks[this.model.indexOf(id) - 1]?.id ?? null;
            if (after !== undefined && after !== id && after !== before) {
                this.surface.run(draft => {
                    draft.move(id, after);
                    return at(id, 0);
                });
            }
        });
        handle.addEventListener('pointercancel', () => {
            drag = null;
            line.remove();
        });
    }

    /** Shows where a dragged block would go and returns the id of the block above, or null for the top. */
    #dropAt(y, line) {
        const page = this.page.getBoundingClientRect();
        this.page.scrollTop += y < page.top + 30 ? -15 : y > page.bottom - 30 ? 15 : 0;
        const elements = [...this.surface.element.children];
        const below = elements.findIndex(element => {
            const box = element.getBoundingClientRect();
            return y < box.top + box.height / 2;
        });
        const index = below < 0 ? elements.length : below;
        const edge = index < elements.length ? elements[index].getBoundingClientRect().top : elements.at(-1).getBoundingClientRect().bottom;
        line.style.top = `${edge - page.top + this.page.scrollTop}px`;
        this.page.append(line);
        return this.model.blocks[index - 1]?.id ?? null;
    }

    #listen() {
        const { signal } = this.#abort;
        const on = (target, type, handler) => target?.addEventListener(type, handler, { signal });
        if (!this.readOnly) {
            this.#makeHandle();
        }
        on(this.surface.element, 'pointerover', event => {
            const id = event.target.closest('[data-k-block]')?.dataset.kBlock;
            if (id && event.buttons === 0) {
                this.#placeHandle(id);
            }
        });
        on(this.surface.element, 'keydown', event => {
            if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k' && this.surface.editable) {
                event.preventDefault();
                this.#run('link');
            }
        });
        on(this.root, 'focusout', event => {
            if (!this.root.contains(event.relatedTarget)) {
                this.#giveBack(() => true);
            }
        });
        on(this.toolbar, 'mousedown', event => event.target.closest('button') && event.preventDefault());
        on(this.toolbar, 'click', event => {
            const command = event.target.closest('button[data-k-command]');
            const menu = event.target.closest('[data-k-menu-button]');
            if (command) {
                this.#run(command.dataset.kCommand);
            } else if (menu) {
                this.#openMenu(menu, menu.dataset.kMenuButton);
            }
        });
        on(this.toolbar, 'change', event => event.target.matches('select') && this.#run('block', event.target.value));
    }
}

/** A block changed again before it was sent needs only its latest content sent. */
function merge(operations, op) {
    if (op.op !== 'setBlock') {
        return false;
    }
    for (let i = operations.length - 1; i >= 0; i--) {
        const earlier = operations[i];
        if (earlier.group !== undefined || !['setBlock', 'checkout', 'checkin'].includes(earlier.op)) {
            return false;
        }
        if (earlier.op === 'setBlock' && earlier.block.id === op.block.id) {
            operations[i] = op;
            return true;
        }
    }
    return false;
}
