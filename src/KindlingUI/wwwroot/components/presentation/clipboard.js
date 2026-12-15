import { fromHtml, plainText, toHtml } from '../../core/text/html.js';
import { fromMarkdown, looksLikeMarkdown } from '../../core/text/markdown.js';
import { newBlock } from '../../core/text/block-model.js';
import { plain } from '../../core/text/runs.js';
import { cleanElements, cleanSlides } from './model.js';

const MARKER = 'data-kindling-deck';

/** Puts elements or slides on the clipboard, with their text and images for other programs. */
export function write(transfer, { elements = [], slides = [] }) {
    const all = [...elements, ...slides.flatMap(slide => slide.elements)];
    const blocks = all.flatMap(element => element.kind === 'image' ? [newBlock('image', { image: element.image })] : element.text ?? []);
    const holder = document.createElement('div');
    holder.setAttribute(MARKER, JSON.stringify({ elements, slides }));
    transfer.setData('text/html', `${holder.outerHTML.slice(0, -'</div>'.length)}${toHtml(blocks, { base: location.href })}</div>`);
    transfer.setData('text/plain', plainText(blocks));
}

/** Reads what was copied or dropped: `{ slides }`, `{ elements }`, `{ files }`, `{ blocks }` or null. */
export function read(transfer) {
    const html = transfer.getData('text/html');
    const text = transfer.getData('text/plain').replace(/\r\n?/g, '\n');
    const own = html.includes(MARKER) ? readOwn(html) : null;
    if (own) {
        return own;
    }
    const files = [...transfer.files];
    if (files.length > 0 && !text.trim()) {
        return { files };
    }
    const blocks = html ? fromHtml(html) : [];
    if (blocks.length > 0) {
        return { blocks };
    }
    if (!text.trim()) {
        return null;
    }
    return { blocks: looksLikeMarkdown(text) ? fromMarkdown(text) : text.replace(/\n$/, '').split('\n').map(line => newBlock('paragraph', { text: plain(line) })) };
}

function readOwn(html) {
    try {
        const raw = JSON.parse(new DOMParser().parseFromString(html, 'text/html').querySelector(`[${MARKER}]`).getAttribute(MARKER));
        const slides = cleanSlides(raw?.slides);
        const elements = cleanElements(raw?.elements);
        return slides.length > 0 ? { slides } : elements.length > 0 ? { elements } : null;
    } catch {
        return null;
    }
}
