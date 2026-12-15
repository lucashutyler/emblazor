import { fill } from '../../core/document-shell.js';
import { keepScale, renderSlide } from './render.js';

const STEPS = { arrowright: 1, arrowdown: 1, ' ': 1, enter: 1, pagedown: 1, n: 1, arrowleft: -1, arrowup: -1, backspace: -1, pageup: -1, p: -1 };

/** Shows the slides one at a time over the whole screen, or the whole window where the browser won't give the screen. */
export class SlideShow {
    #drawn = null;
    #shownAt = 0;

    constructor({ model, classes, text, label, from, onClose }) {
        this.model = model;
        this.classes = classes;
        this.text = text;
        this.current = from;
        this.dialog = document.createElement('dialog');
        this.dialog.dataset.eDeckShow = '';
        this.dialog.setAttribute('aria-label', label);
        this.screen = document.createElement('div');
        this.screen.tabIndex = -1;
        this.position = document.createElement('p');
        this.position.dataset.eSrOnly = '';
        this.position.setAttribute('aria-live', 'polite');
        this.place = document.createElement('div');
        this.place.dataset.eDeckCanvas = '';
        this.screen.append(this.position, this.place);
        this.dialog.append(this.screen);
        document.body.append(this.dialog);

        this.dialog.addEventListener('keydown', event => this.#onKey(event));
        this.dialog.addEventListener('click', event => this.#onClick(event));
        this.dialog.addEventListener('close', () => {
            stopScaling();
            if (document.fullscreenElement === this.screen) {
                void document.exitFullscreen();
            }
            this.dialog.remove();
            onClose(this.current);
        }, { once: true });
        // Escape leaves the full screen without reaching the dialog.
        this.screen.addEventListener('fullscreenchange', () => document.fullscreenElement !== this.screen && this.close());
        this.dialog.showModal();
        this.screen.focus();
        const stopScaling = keepScale(this.place);
        // A dialog itself can't be made full screen, and some browsers have no full screen at all.
        this.screen.requestFullscreen?.().catch(() => {});
        this.draw();
    }

    close() {
        this.dialog.close();
    }

    draw() {
        const { slides } = this.model;
        const found = slides.findIndex(slide => slide.id === this.current);
        // When someone removes the slide being shown, the one after it takes its place.
        const at = found < 0 ? Math.min(this.#shownAt, slides.length - 1) : found;
        this.#shownAt = Math.max(0, at);
        const slide = slides[at];
        if (!slide) {
            this.close();
            return;
        }
        this.current = slide.id;
        if (slide !== this.#drawn) {
            this.#drawn = slide;
            this.place.replaceChildren(renderSlide(slide, this.classes));
        }
        const position = fill(this.text.slideNumber, at + 1, slides.length);
        if (this.position.textContent !== position) {
            this.position.textContent = position;
        }
    }

    #go(to) {
        const { slides } = this.model;
        this.current = slides[Math.min(Math.max(to, 0), slides.length - 1)].id;
        this.draw();
    }

    get #at() {
        return this.model.slides.findIndex(slide => slide.id === this.current);
    }

    #onKey(event) {
        const key = event.key.toLowerCase();
        if (event.ctrlKey || event.metaKey || event.altKey || (key === 'enter' && event.target.closest('a[href]'))) {
            return;
        }
        if (key === 'home' || key === 'end') {
            event.preventDefault();
            this.#go(key === 'home' ? 0 : this.model.slides.length - 1);
        } else if (STEPS[key]) {
            event.preventDefault();
            this.#go(this.#at + STEPS[key]);
        }
    }

    #onClick(event) {
        const link = event.target.closest('a[href]');
        if (link) {
            event.preventDefault();
            window.open(link.href, '_blank', 'noopener');
            return;
        }
        this.#go(this.#at + (event.clientX < innerWidth / 4 ? -1 : 1));
    }
}
