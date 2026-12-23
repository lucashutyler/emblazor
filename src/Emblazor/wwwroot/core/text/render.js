import { classList } from '../dom.js';
import { isImage, isLink } from './url.js';
import { join } from './runs.js';

const TAGS = { paragraph: 'p', quote: 'blockquote', code: 'pre' };
const HEADING_TAGS = { 1: 'h1', 2: 'h2', 3: 'h3', 4: 'h4', 5: 'h5', 6: 'h6' };
const MARK_TAGS = [['bold', 'strong'], ['italic', 'em'], ['underline', 'u'], ['strike', 's']];
const READ_TAGS = { STRONG: 'bold', B: 'bold', EM: 'italic', I: 'italic', U: 'underline', S: 'strike', STRIKE: 'strike', DEL: 'strike', CODE: 'code' };

/**
 * A block as an element for editing. Each place that holds text is marked `data-e-runs`, and holds exactly the
 * block's characters, so offsets in one are offsets in the other.
 */
export function renderBlock(block, classes, { doc = document, label = '' } = {}) {
    const make = (tag, name) => {
        const element = doc.createElement(tag);
        element.className = classList(classes[name]).join(' ');
        return element;
    };
    let root;
    if (block.kind === 'listItem') {
        root = make(block.list === 'numbered' ? 'ol' : 'ul', 'list');
        root.dataset.list = block.list;
        root.dataset.indent = block.level ?? 0;
        const item = make('li', 'listItem');
        let holder = item;
        if (block.list === 'check') {
            const box = doc.createElement('input');
            box.type = 'checkbox';
            box.checked = block.checked === true;
            box.contentEditable = 'false';
            box.tabIndex = -1;
            box.setAttribute('aria-label', label);
            holder = doc.createElement('span');
            item.append(box, holder);
        }
        renderText(holder, block.text, classes, doc);
        root.append(item);
    } else if (block.kind === 'image') {
        root = make('figure', 'image');
        root.contentEditable = 'false';
        const picture = make('img', 'picture');
        if (isImage(block.image.source)) {
            picture.src = block.image.source.replace(/</g, '%3C').replace(/>/g, '%3E').replace(/"/g, '%22');
        }
        picture.alt = block.image.alt ?? '';
        picture.loading = 'lazy';
        picture.draggable = false;
        if (block.image.width) {
            picture.width = block.image.width;
        }
        root.append(picture);
    } else if (block.kind === 'divider') {
        // A rule can't hold a caret beside it, so it sits in an element that can be selected.
        root = doc.createElement('div');
        root.contentEditable = 'false';
        root.append(make('hr', 'divider'));
    } else if (block.kind === 'table') {
        root = make('table', 'table');
        const body = doc.createElement('tbody');
        root.append(body);
        block.table.rows.forEach((cells, r) => {
            const row = doc.createElement('tr');
            cells.forEach((runs, c) => {
                const isHeader = r === 0 && block.table.header === true;
                const cell = make(isHeader ? 'th' : 'td', isHeader ? 'tableHeaderCell' : 'tableCell');
                if (isHeader) {
                    cell.scope = 'col';
                }
                cell.dataset.eCell = `${r},${c}`;
                renderText(cell, runs, classes, doc);
                row.append(cell);
            });
            body.append(row);
        });
    } else {
        root = make(block.kind === 'heading' ? HEADING_TAGS[block.level] : TAGS[block.kind], block.kind);
        if (block.kind === 'heading') {
            root.dataset.level = block.level;
        }
        renderText(root, block.text, classes, doc);
    }
    if (block.align) {
        root.dataset.align = block.align;
    }
    root.dataset.eBlock = block.id;
    return root;
}

export function renderText(holder, runs, classes, doc = document) {
    holder.dataset.eRuns = '';
    holder.replaceChildren(...(runs ?? []).map(run => renderRun(run, classes, doc)));
    // An empty line needs something in it to have a height and take a caret.
    if (!runs?.length || runs.at(-1).text.endsWith('\n')) {
        holder.append(doc.createElement('br'));
    }
}

function renderRun(run, classes, doc) {
    let node = doc.createTextNode(run.text);
    const wrap = (tag, name) => {
        const element = doc.createElement(tag);
        element.className = classList(classes[name]).join(' ');
        element.append(node);
        node = element;
    };
    if (run.code) {
        wrap('code', 'inlineCode');
    }
    for (const [mark, tag] of MARK_TAGS.toReversed()) {
        if (run[mark]) {
            wrap(tag);
        }
    }
    if (run.link && isLink(run.link)) {
        wrap('a', 'link');
        node.setAttribute('href', run.link);
        node.rel = 'noopener nofollow';
    }
    return node;
}

/** What an element that holds text says, after the browser has changed it on its own, as it does for an input method. */
export function readText(holder) {
    const runs = [];
    const read = (node, marks) => {
        if (node.nodeType === Node.TEXT_NODE) {
            runs.push({ text: node.data.replace(/ /g, ' '), ...marks });
            return;
        }
        const own = { ...marks };
        const mark = READ_TAGS[node.tagName];
        if (mark) {
            own[mark] = true;
        } else if (node.tagName === 'A' && isLink(node.getAttribute('href'))) {
            own.link = node.getAttribute('href');
        }
        node.childNodes.forEach(child => read(child, own));
    };
    holder.childNodes.forEach(child => read(child, {}));
    return join(runs);
}

/** Numbers list items and closes the gap between those that follow one another. */
export function numberLists(blocks, elements) {
    const counts = [];
    blocks.forEach((block, i) => {
        const element = elements[i];
        if (block.kind !== 'listItem') {
            counts.length = 0;
            return;
        }
        const level = block.level ?? 0;
        counts.length = Math.min(counts.length, level + 1);
        const numbered = block.list === 'numbered';
        counts[level] = numbered ? (counts[level] ?? 0) + 1 : 0;
        if (numbered && element.start !== counts[level]) {
            element.start = counts[level];
        }
        const joined = blocks[i + 1]?.kind === 'listItem';
        if (element.hasAttribute('data-joined') !== joined) {
            element.toggleAttribute('data-joined', joined);
        }
    });
}

