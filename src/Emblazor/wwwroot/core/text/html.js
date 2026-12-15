import { chunk } from '../chunk.js';
import { newBlock } from './block-model.js';
import { join, plain, textOf, withFormat } from './runs.js';
import { classStyles, styleOf } from './styles.js';
import { isImage, isLink } from './url.js';

const MAX_DEPTH = 200;
const MAX_ROWS = 200;
const MAX_COLUMNS = 30;

// Blank paragraphs of our own are told from the ones that pages use for spacing.
const BLANK = 'data-e-blank';
const SKIP = new Set(['SCRIPT', 'STYLE', 'TEMPLATE', 'NOSCRIPT', 'IFRAME', 'OBJECT', 'EMBED', 'SVG', 'MATH', 'HEAD', 'TITLE', 'META', 'LINK', 'SELECT', 'TEXTAREA', 'BUTTON', 'INPUT', 'CANVAS', 'VIDEO', 'AUDIO']);
const BLOCKS = new Set(['P', 'DIV', 'SECTION', 'ARTICLE', 'ASIDE', 'HEADER', 'FOOTER', 'MAIN', 'NAV', 'FIGURE', 'FIGCAPTION', 'ADDRESS', 'DL', 'DT', 'DD', 'BLOCKQUOTE', 'PRE', 'UL', 'OL', 'LI', 'TABLE', 'HR', 'H1', 'H2', 'H3', 'H4', 'H5', 'H6', 'FORM', 'FIELDSET', 'DETAILS', 'SUMMARY']);
const MARKS = { B: 'bold', STRONG: 'bold', I: 'italic', EM: 'italic', CITE: 'italic', U: 'underline', INS: 'underline', S: 'strike', STRIKE: 'strike', DEL: 'strike', CODE: 'code', KBD: 'code', SAMP: 'code', TT: 'code' };

/**
 * Pasted HTML as blocks. The markup is parsed in a document that never runs or loads anything, and only text, known
 * formats and allowed addresses are read from it; nothing of it reaches the page.
 */
export function fromHtml(html, parser = new DOMParser()) {
    const page = parser.parseFromString(html, 'text/html');
    const reader = new Reader(classStyles(page));
    reader.read(page.body, {}, { kind: 'paragraph' }, 0);
    reader.end();
    return reader.blocks;
}

class Reader {
    blocks = [];
    #runs = [];
    #block = null;
    #styles;

    constructor(styles) {
        this.#styles = styles;
    }

    end() {
        const runs = withSpaces(trimmed(this.#runs, this.#block?.kind === 'code'));
        if (runs.length > 0) {
            this.blocks.push(newBlock(this.#block.kind, { ...this.#block, text: runs }));
        }
        this.#runs = [];
        this.#block = null;
    }

    #text(text, marks, block) {
        this.#block ??= block;
        this.#runs.push({ text, ...marks });
    }

    read(node, marks, block, depth) {
        if (node.nodeType === Node.TEXT_NODE) {
            // A space that doesn't break is an ordinary one here, but one that was put there on purpose, so it's kept until the rest are trimmed.
            const text = block.kind === 'code' || block.preserve ? node.data : node.data.replace(/[^\S ]+/g, ' ');
            this.#text(text, marks, block);
            return;
        }
        if (node.nodeType !== Node.ELEMENT_NODE || SKIP.has(node.tagName.toUpperCase()) || depth > MAX_DEPTH) {
            return;
        }
        const style = styleOf(node, this.#styles);
        if (style['display'] === 'none' || /\bmso-(list\s*:\s*ignore|special-format\s*:\s*(bullet|numbullet))/i.test(node.getAttribute('style') ?? '')) {
            return;
        }
        if (node.tagName === 'BR') {
            this.#text('\n', marks, block);
            return;
        }
        const own = marksOf(node, style, marks);
        if (!BLOCKS.has(node.tagName)) {
            if (node.tagName === 'IMG') {
                this.#image(node, marks, block);
                return;
            }
            this.#children(node, own, block, depth);
            return;
        }
        // A paragraph inside a list item is that item's text.
        if (node.tagName === 'P' && block.kind === 'listItem' && this.#runs.every(run => run.text.trim() === '')) {
            this.#children(node, own, block, depth);
            return;
        }
        this.end();
        this.#readBlock(node, own, block, style, depth);
        this.end();
    }

    #children(node, marks, block, depth) {
        if (node.hasAttribute(BLANK)) {
            this.blocks.push(newBlock(block.kind, block));
            return;
        }
        node.childNodes.forEach(child => this.read(child, marks, block, depth + 1));
    }

    #readBlock(node, marks, block, style, depth) {
        const align = ['center', 'right'].includes(style['text-align'] ?? node.getAttribute('align')) ? style['text-align'] ?? node.getAttribute('align') : undefined;
        const heading = /^H([1-6])$/.exec(node.tagName);
        if (node.tagName === 'HR') {
            this.blocks.push(newBlock('divider'));
        } else if (node.tagName === 'TABLE') {
            this.#table(node);
        } else if (heading) {
            const { bold, ...rest } = marks;
            this.#children(node, rest, { kind: 'heading', level: Number(heading[1]), align }, depth);
        } else if (node.tagName === 'PRE') {
            this.#children(node, {}, { kind: 'code' }, depth);
        } else if (node.tagName === 'BLOCKQUOTE') {
            this.#children(node, marks, { kind: 'quote' }, depth);
        } else if (node.tagName === 'UL' || node.tagName === 'OL') {
            // Google Docs and old HTML nest a list beside an item, not inside one; either way it's one level in.
            const level = block.listDepth ?? 0;
            this.#children(node, marks, { kind: 'paragraph', list: node.tagName === 'OL' ? 'numbered' : 'bullet', listDepth: level + 1 }, depth);
        } else if (node.tagName === 'LI') {
            this.#children(node, marks, listItem(node, block), depth);
        } else {
            this.#children(node, marks, officeListItem(node) ?? { ...block, ...(block.kind === 'paragraph' || block.kind === 'listItem' ? { kind: 'paragraph', align } : {}), preserve: /^(pre|break)/.test(style['white-space'] ?? '') }, depth);
        }
    }

    #image(node, marks, block) {
        const source = node.getAttribute('src') ?? '';
        const alt = node.getAttribute('alt') ?? '';
        if (!isImage(source) || !/^https?:/i.test(source)) {
            this.#text(alt, marks, block);
            return;
        }
        this.end();
        const width = Number(node.getAttribute('width'));
        this.blocks.push(newBlock('image', { image: { source, ...(alt ? { alt: alt.slice(0, 1000) } : {}), ...(Number.isInteger(width) && width >= 16 && width <= 4000 ? { width } : {}) } }));
    }

    #table(node) {
        const rows = [...node.rows].map(row => [...row.cells].flatMap(cell => [readInlineHtml(cell, this.#styles), ...Array.from({ length: Math.min(cell.colSpan || 1, MAX_COLUMNS) - 1 }, () => [])]).slice(0, MAX_COLUMNS));
        const width = Math.max(0, ...rows.map(row => row.length));
        if (width === 0) {
            return;
        }
        const header = node.rows[0].parentElement.tagName === 'THEAD' || [...node.rows[0].cells].every(cell => cell.tagName === 'TH');
        chunk(rows, MAX_ROWS).forEach((part, i) => {
            this.blocks.push(newBlock('table', { table: { rows: part.map(row => Array.from({ length: width }, (_, c) => row[c] ?? [])), ...(header && i === 0 ? { header: true } : {}) } }));
        });
    }
}

function readInlineHtml(element, styles) {
    const reader = new Reader(styles);
    element.childNodes.forEach(node => reader.read(node, {}, { kind: 'paragraph' }, 0));
    reader.end();
    return flatten(reader.blocks);
}

/** Blocks as the text of one place, a line each. */
export function flatten(blocks) {
    const lines = blocks.flatMap(block => block.kind === 'table' ? block.table.rows.map(row => row.flatMap((cell, i) => i > 0 ? [{ text: '\t' }, ...cell] : cell)) : [block.text ?? plain(block.image?.alt ?? '')]);
    return join(lines.flatMap((line, i) => i > 0 ? [{ text: '\n' }, ...line] : line));
}

// Text of nothing but spaces is how pages and office programs keep a paragraph open, not something that was written.
function withSpaces(runs) {
    return runs.some(run => /\S/.test(run.text)) ? runs.map(run => ({ ...run, text: run.text.replace(/\u00a0/g, ' ') })) : [];
}

function trimmed(runs, isCode) {
    if (isCode) {
        return join(runs.map(run => ({ text: run.text }))).map(run => ({ text: run.text.replace(/^\n|\n$/g, '') })).filter(run => run.text);
    }
    // White space collapses across elements too.
    const result = [];
    let last = '\n';
    for (const run of runs) {
        const text = run.text.replace(/ +\n/g, '\n').replace(/\n +/g, '\n');
        const kept = /[ \t\n\r]$/.test(last) ? text.replace(/^ +/, '') : text;
        if (kept) {
            result.push({ ...run, text: kept });
            last = kept;
        }
    }
    const all = join(result);
    while (all.length > 0) {
        const end = all.at(-1);
        const text = end.text.replace(/[ \t\n\r]+$/, '');
        if (text === end.text) {
            break;
        }
        all.pop();
        if (text) {
            all.push({ ...end, text });
        }
    }
    while (all[0] && all[0].text.startsWith('\n')) {
        const text = all[0].text.replace(/^\n+/, '');
        all.splice(0, 1, ...(text ? [{ ...all[0], text }] : []));
    }
    return all;
}

function listItem(node, block) {
    const box = node.querySelector(':scope > input[type="checkbox"], :scope > label > input[type="checkbox"], :scope > p > input[type="checkbox"]');
    const isCheck = box !== null || node.getAttribute('role') === 'checkbox';
    const level = Number(node.getAttribute('aria-level')) || block.listDepth || 1;
    return {
        kind: 'listItem',
        list: isCheck ? 'check' : block.list ?? 'bullet',
        checked: isCheck && (box?.hasAttribute('checked') || node.getAttribute('aria-checked') === 'true'),
        level: Math.min(level - 1, 8),
        listDepth: block.listDepth ?? 1,
    };
}

// Word and PowerPoint write list items as paragraphs, with the bullet or number as text in a part they mark.
function officeListItem(node) {
    const style = node.getAttribute('style') ?? '';
    const bullet = node.querySelector(':scope > [style*="mso-special-format"]')?.getAttribute('style');
    if (bullet) {
        const indent = /margin-left\s*:\s*([\d.]+)in/i.exec(style);
        return { kind: 'listItem', list: /numbullet/i.test(bullet) ? 'numbered' : 'bullet', level: Math.min(Math.max(Math.round(Number(indent?.[1] ?? 0) / 0.5 - 0.5), 0), 8) };
    }
    const level = /mso-list\s*:[^;]*\blevel(\d+)/i.exec(style);
    if (!level) {
        return null;
    }
    const marker = /\d|^\s*[a-z]{1,4}[.)]/i.test(node.querySelector('[style*="mso-list"]')?.textContent.trim() ?? '');
    return { kind: 'listItem', list: marker ? 'numbered' : 'bullet', level: Math.min(Number(level[1]) - 1, 8) };
}

function marksOf(node, style, marks) {
    const changes = {};
    if (MARKS[node.tagName]) {
        changes[MARKS[node.tagName]] = true;
    }
    if (node.tagName === 'A' && isLink(node.getAttribute('href'))) {
        changes.link = node.getAttribute('href');
    }
    // Google Docs wraps everything in a <b> that isn't bold, and says what is in styles.
    const weight = style['font-weight'];
    if (weight) {
        changes.bold = weight === 'bold' || weight === 'bolder' || Number(weight) >= 600;
    }
    if (style['font-style']) {
        changes.italic = /italic|oblique/.test(style['font-style']);
    }
    const decoration = style['text-decoration'] ?? style['text-decoration-line'];
    if (decoration) {
        changes.underline = decoration.includes('underline') && !changes.link && !marks.link;
        changes.strike = decoration.includes('line-through');
    }
    const { text, ...result } = withFormat({ text: '', ...marks }, changes);
    return result;
}

export function plainText(blocks) {
    return blocks.map(block => {
        switch (block.kind) {
            case 'divider': return '---';
            case 'image': return block.image.alt ?? '';
            case 'table': return block.table.rows.map(row => row.map(cell => textOf(cell).replace(/\n/g, ' ')).join('\t')).join('\n');
            default: return textOf(block.text);
        }
    }).join('\n');
}

/** Blocks as plain, semantic HTML for the clipboard. */
export function toHtml(blocks, { base = '' } = {}) {
    let html = '';
    const open = [];
    const closeTo = depth => {
        while (open.length > depth) {
            html += `</li></${open.pop()}>`;
        }
    };
    for (const block of blocks) {
        if (block.kind !== 'listItem') {
            closeTo(0);
            html += blockHtml(block, base);
            continue;
        }
        const tag = block.list === 'numbered' ? 'ol' : 'ul';
        const depth = (block.level ?? 0) + 1;
        closeTo(depth);
        if (open.length === depth && open.at(-1) !== tag) {
            closeTo(depth - 1);
        } else if (open.length === depth) {
            html += '</li>';
        }
        while (open.length < depth) {
            html += `<${tag}>${open.length < depth - 1 ? '<li>' : ''}`;
            open.push(tag);
        }
        html += `<li${blank(block)}>${block.list === 'check' ? `<input type="checkbox" disabled${block.checked ? ' checked' : ''}> ` : ''}${runsHtml(block.text)}`;
    }
    closeTo(0);
    return html;
}

function blockHtml(block, base) {
    const align = `${block.align ? ` style="text-align:${block.align}"` : ''}${blank(block)}`;
    switch (block.kind) {
        case 'heading': return `<h${block.level}${align}>${runsHtml(block.text)}</h${block.level}>`;
        case 'quote': return `<blockquote${blank(block)}>${runsHtml(block.text)}</blockquote>`;
        case 'code': return `<pre${blank(block)}><code>${escape(textOf(block.text))}</code></pre>`;
        case 'divider': return '<hr>';
        case 'image': {
            const source = base ? new URL(block.image.source, base).href : block.image.source;
            return `<p${align}><img src="${escape(source)}" alt="${escape(block.image.alt ?? '')}"${block.image.width ? ` width="${block.image.width}"` : ''}></p>`;
        }
        case 'table': return `<table>${block.table.rows.map((row, r) => {
            const tag = r === 0 && block.table.header ? 'th' : 'td';
            return `<tr>${row.map(cell => `<${tag}>${runsHtml(cell)}</${tag}>`).join('')}</tr>`;
        }).join('')}</table>`;
        default: return `<p${align}>${runsHtml(block.text)}</p>`;
    }
}

const blank = block => ['divider', 'image', 'table'].includes(block.kind) || textOf(block.text) ? '' : ` ${BLANK}`;

function runsHtml(runs) {
    let before = '\n';
    return (runs ?? []).map((run, i) => {
        // HTML drops spaces at the ends of a line and after another space.
        const spaced = [...run.text].map((char, at, all) => {
            const next = all[at + 1] ?? (i === runs.length - 1 ? '\n' : 'a');
            const kept = char === ' ' && (/\s/.test(before) || next === '\n') ? '\u00a0' : char;
            before = char;
            return kept;
        }).join('');
        let html = escape(spaced).replace(/\n/g, '<br>');
        for (const [mark, tag] of [['code', 'code'], ['strike', 's'], ['underline', 'u'], ['italic', 'em'], ['bold', 'strong']]) {
            html = run[mark] ? `<${tag}>${html}</${tag}>` : html;
        }
        return run.link ? `<a href="${escape(run.link)}">${html}</a>` : html;
    }).join('');
}

function escape(text) {
    return String(text).replace(/[&<>"]/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[char]);
}
