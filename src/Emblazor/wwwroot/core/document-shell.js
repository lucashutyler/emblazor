import { classList, slot } from './dom.js';

const REASONS = { 'checked-out': 'lostCheckedOut', changed: 'lostChanged', limit: 'lostLimit', group: 'lostChanged', deleted: 'lostDeleted' };

/** The status line and the notices around a document: what is saved, what wasn't kept and why saving stopped. */
export class DocumentShell {
    #lost = [];

    constructor(root, { text, buttonClass, readOnly }) {
        this.root = root;
        this.text = text;
        this.buttonClass = buttonClass;
        this.readOnly = readOnly;
        this.status = slot(root, 'status');
        this.notices = slot(root, 'notice');
        this.showStatus();
    }

    showStatus() {
        this.status.hidden = false;
        this.status.removeAttribute('data-e-reserved');
    }

    state(name, message) {
        this.root.dataset.state = name;
        const label = this.text[name];
        this.status.textContent = message && name !== 'saved' ? message : this.readOnly && name === 'saved' ? this.text.readOnly : label;
    }

    /** Something to know now, until the next one. */
    tell(message) {
        this.#show([paragraph(message)], [[this.text.dismiss, () => this.dismiss()]]);
    }

    /** Lists edits the server didn't keep, `{ name, content, why }`, until they are dismissed. */
    listLost(items) {
        this.#lost.push(...items);
        const list = document.createElement('ul');
        list.style.maxHeight = '10rem';
        list.style.overflow = 'auto';
        for (const { name, content, why } of this.#lost.slice(0, 200)) {
            const item = document.createElement('li');
            item.textContent = [name, content, this.text[REASONS[why]] ?? why].filter(Boolean).join(' · ');
            list.append(item);
        }
        this.#show([paragraph(this.text.lostTitle), list], [[this.text.dismiss, () => this.dismiss()]]);
    }

    refuse(message, download) {
        this.#show([paragraph(message)], [[this.text.loadStored, () => location.reload()], [this.text.downloadCopy, download]]);
    }

    dismiss() {
        this.#lost = [];
        this.notices.hidden = true;
        this.notices.replaceChildren();
    }

    #show(content, actions) {
        const bar = document.createElement('div');
        bar.style.cssText = 'display:flex;flex-wrap:wrap;gap:0.5rem';
        for (const [label, run] of actions) {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = classList(this.buttonClass).join(' ');
            button.textContent = label;
            button.addEventListener('click', run);
            bar.append(button);
        }
        this.notices.hidden = false;
        this.notices.replaceChildren(...content, bar);
    }
}

function paragraph(text) {
    const element = document.createElement('div');
    element.textContent = text;
    return element;
}

export function fill(format, ...values) {
    return values.reduce((result, value, i) => result.replace(`{${i}}`, value), format);
}

/** Offers a file made in the page as a download. */
export function download(name, parts, type) {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(new Blob(parts, { type }));
    link.download = name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 60000);
}
