import { classList } from '../../core/dom.js';
import { fill } from '../../core/document-shell.js';
import { keepScale, renderSlide } from './render.js';

const DRAG_FROM = 4;

/**
 * The slides as a list of pictures to choose from. Only those in view are drawn. The host's part: `open(id)`,
 * `move(id, after)` with the id to go below or null for the start, `command(name)`, `enter()` to go to the slide
 * itself, `titleOf(slide)`, `undo()` and `redo()`.
 */
export class SlideList {
    #items = new Map();
    #visible = new Set();
    #abort = new AbortController();
    #drag = null;

    constructor(element, { model, classes, text, host }) {
        this.element = element;
        this.model = model;
        this.classes = classes;
        this.text = text;
        this.host = host;
        this.current = null;
        this.editable = false;
        this.line = document.createElement('div');
        this.line.dataset.eDeckDrop = '';
        this.observer = new IntersectionObserver(entries => {
            for (const { target, isIntersecting } of entries) {
                this.#visible[isIntersecting ? 'add' : 'delete'](target.dataset.eDeckItem);
                this.#drawThumbnail(target.dataset.eDeckItem);
            }
        }, { root: element, rootMargin: '100%' });
        this.#listen();
    }

    dispose() {
        this.stopScaling?.();
        this.observer.disconnect();
        this.#abort.abort();
    }

    show(id) {
        const changed = id !== this.current;
        this.current = id;
        this.draw();
        if (changed) {
            this.#reveal(this.#items.get(id)?.item);
        }
    }

    // Not scrollIntoView, which would scroll the page to the list as well.
    #reveal(item) {
        if (!item) {
            return;
        }
        const view = this.element.getBoundingClientRect();
        const box = item.getBoundingClientRect();
        const past = (start, end, from, to) => (start < from ? start - from : Math.max(0, Math.min(end - to, start - from)));
        this.element.scrollBy({ top: past(box.top, box.bottom, view.top, view.bottom), left: past(box.left, box.right, view.left, view.right) });
    }

    draw() {
        const { slides } = this.model;
        const present = new Set(slides.map(slide => slide.id));
        for (const [id, { item }] of [...this.#items]) {
            if (!present.has(id)) {
                this.observer.unobserve(item);
                item.remove();
                this.#items.delete(id);
                this.#visible.delete(id);
            }
        }
        let next = this.element.firstElementChild;
        slides.forEach((slide, i) => {
            const { item, number } = this.#items.get(slide.id) ?? this.#make(slide.id);
            number.textContent = i + 1;
            item.setAttribute('aria-selected', String(slide.id === this.current));
            const label = [fill(this.text.slideNumber, i + 1, slides.length), this.host.titleOf(slide)].filter(Boolean).join(': ');
            if (item.getAttribute('aria-label') !== label) {
                item.setAttribute('aria-label', label);
            }
            if (next === item) {
                next = next.nextElementSibling;
            } else {
                this.element.insertBefore(item, next);
            }
            this.#drawThumbnail(slide.id);
        });
        if (slides.length > 0) {
            // Measures a thumbnail, so it can't start before there is one.
            this.stopScaling ??= keepScale(this.element, () => this.element.querySelector('[data-e-deck-thumbnail]')?.clientWidth ?? 0);
        }
        const open = this.#items.get(this.current)?.item;
        open ? this.element.setAttribute('aria-activedescendant', open.id) : this.element.removeAttribute('aria-activedescendant');
    }

    #make(id) {
        const item = document.createElement('div');
        item.className = classList(this.classes.slideItem).join(' ');
        item.dataset.eDeckItem = id;
        item.id = `${this.element.closest('[data-e-id]').dataset.eId}-${id}`;
        item.setAttribute('role', 'option');
        const number = document.createElement('span');
        number.setAttribute('aria-hidden', 'true');
        const thumbnail = document.createElement('div');
        thumbnail.dataset.eDeckThumbnail = '';
        thumbnail.setAttribute('aria-hidden', 'true');
        thumbnail.inert = true;
        item.append(number, thumbnail);
        const made = { item, number, thumbnail, slide: null };
        this.#items.set(id, made);
        this.observer.observe(item);
        return made;
    }

    #drawThumbnail(id) {
        const made = this.#items.get(id);
        const slide = this.#visible.has(id) ? this.model.slide(id) : null;
        if (made && made.slide !== slide) {
            made.slide = slide;
            made.thumbnail.replaceChildren(...(slide ? [renderSlide(slide, this.classes)] : []));
        }
    }

    #listen() {
        const { signal } = this.#abort;
        const on = (type, handler) => this.element.addEventListener(type, handler, { signal });
        on('keydown', event => this.#onKey(event));
        on('pointerdown', event => {
            const id = event.target.closest('[data-e-deck-item]')?.dataset.eDeckItem;
            // A finger scrolls the list, so touch reorders through the menu.
            if (id && event.button === 0 && event.pointerType !== 'touch') {
                this.#drag = { id, x: event.clientX, y: event.clientY, after: undefined };
            }
        });
        on('pointermove', event => {
            const drag = this.#drag;
            if (drag && this.editable && (drag.after !== undefined || Math.hypot(event.clientX - drag.x, event.clientY - drag.y) >= DRAG_FROM)) {
                this.element.setPointerCapture(event.pointerId);
                drag.after = this.#dropAt(event);
            }
        });
        on('pointerup', event => {
            const { id, after } = this.#drag ?? {};
            this.#endDrag();
            if (id && after === undefined) {
                this.host.open(id);
            } else if (id) {
                this.host.move(id, after);
            } else if (event.pointerType === 'touch') {
                const touched = event.target.closest('[data-e-deck-item]')?.dataset.eDeckItem;
                touched && this.host.open(touched);
            }
        });
        on('pointercancel', () => this.#endDrag());
        on('dblclick', () => this.host.enter());
    }

    #endDrag() {
        this.#drag = null;
        this.line.remove();
    }

    /** Shows where a dragged slide would go, and returns the id of the one before, or null for the start. */
    #dropAt({ clientX, clientY }) {
        const across = getComputedStyle(this.element).flexDirection === 'row';
        const list = this.element.getBoundingClientRect();
        const [position, start, end, size] = across ? [clientX, 'left', 'right', 'width'] : [clientY, 'top', 'bottom', 'height'];
        this.element[across ? 'scrollLeft' : 'scrollTop'] += position < list[start] + 30 ? -12 : position > list[end] - 30 ? 12 : 0;
        const boxes = this.model.slides.map(slide => this.#items.get(slide.id).item.getBoundingClientRect());
        const below = boxes.findIndex(box => position < box[start] + box[size] / 2);
        const index = below < 0 ? boxes.length : below;
        const edge = index < boxes.length ? boxes[index][start] : boxes.at(-1)[end];
        this.line.dataset.across = String(across);
        this.line.style.cssText = `${start}:${edge - list[start] + this.element[across ? 'scrollLeft' : 'scrollTop']}px`;
        this.element.append(this.line);
        return this.model.slides[index - 1]?.id ?? null;
    }

    #onKey(event) {
        const { slides } = this.model;
        const at = slides.findIndex(slide => slide.id === this.current);
        const command = event.ctrlKey || event.metaKey;
        const key = event.key.toLowerCase();
        const by = { arrowup: -1, arrowleft: -1, arrowdown: 1, arrowright: 1 }[key];
        const to = { home: 0, end: slides.length - 1 }[key];
        if (by && (command || event.altKey)) {
            this.host.command(by < 0 ? 'moveSlideUp' : 'moveSlideDown');
        } else if (by || to !== undefined) {
            const next = slides[to ?? at + by];
            next && this.host.open(next.id);
        } else if (key === 'delete' || key === 'backspace') {
            this.host.command('deleteSlide');
        } else if (command && key === 'd') {
            this.host.command('duplicateSlide');
        } else if (command && key === 'z') {
            event.shiftKey ? this.host.redo() : this.host.undo();
        } else if (command && key === 'y') {
            this.host.redo();
        } else if (key === 'enter') {
            this.host.enter();
        } else {
            return;
        }
        event.preventDefault();
    }
}
