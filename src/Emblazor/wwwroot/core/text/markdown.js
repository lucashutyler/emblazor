import { newBlock } from './block-model.js';
import { join, textOf, withFormat } from './runs.js';
import { isImage, isLink } from './url.js';

const MAX_NESTING = 20;
const MAX_ALT = 1000;

// Markers that touch would be read as one, and this is nothing to every reader of Markdown.
const SEPARATOR = '<!-- -->';

/**
 * Markdown as blocks: CommonMark's headings, paragraphs, lists, quotes, code, rules, images and inline formatting, and
 * GitHub's tables, task lists and strikethrough. HTML in it is kept as the text it is.
 */
export function fromMarkdown(source) {
    const lines = source.replace(/^﻿/, '').replace(/\r\n?/g, '\n').split('\n');
    const references = readReferences(lines);
    const blocks = [];
    const inline = text => readInline(text, references);
    const add = (kind, values) => blocks.push(newBlock(kind, values));
    const indents = [];
    let open = null;

    for (let i = 0; i < lines.length; i++) {
        const line = lines[i].replace(/\t/g, '    ');
        if (line.trim() === '') {
            open = null;
            continue;
        }
        const fence = /^( *)(`{3,}|~{3,})\s*([^`]*)$/.exec(line);
        if (fence) {
            const [, indent, marker] = fence;
            const body = [];
            const end = new RegExp(`^ {0,3}${marker[0]}{${marker.length},}\\s*$`);
            while (++i < lines.length && !end.test(lines[i].trimStart())) {
                body.push(lines[i].startsWith(indent) ? lines[i].slice(indent.length) : lines[i].trimStart());
            }
            add('code', { text: body.length ? [{ text: body.join('\n') }] : [] });
            open = null;
            continue;
        }
        const item = /^( *)([-*+]|\d{1,9}[.)])(?: +(.*)|$)/.exec(line);
        const isRule = /^ {0,3}([-*_])( *\1){2,} *$/.test(line);
        if (item && !isRule) {
            const width = item[1].length;
            while (indents.length > 0 && indents.at(-1) > width) {
                indents.pop();
            }
            if (indents.length === 0 || width > indents.at(-1) + 1) {
                indents.push(width);
            }
            const task = /^\[([ xX])\] +(.*)$/.exec(item[3] ?? '');
            open = {
                kind: 'listItem',
                list: task ? 'check' : /\d/.test(item[2]) ? 'numbered' : 'bullet',
                checked: task !== null && task[1] !== ' ',
                level: indents.length - 1,
                text: task ? task[2] : item[3] ?? '',
            };
            blocks.push(open);
            continue;
        }
        if (!open && !line.startsWith(' ')) {
            indents.length = 0;
        }
        if (isRule && !(open?.kind === 'paragraph' && /^ {0,3}-+ *$/.test(line))) {
            add('divider');
            open = null;
            continue;
        }
        const heading = /^ {0,3}(#{1,6})(?: +(.*?))?(?: +#+)? *$/.exec(line);
        if (heading) {
            add('heading', { level: heading[1].length, text: inline(heading[2] ?? '') });
            open = null;
            continue;
        }
        if (open?.kind === 'paragraph' && /^ {0,3}(=+|-{2,}) *$/.test(line)) {
            open.kind = 'heading';
            open.level = line.trim()[0] === '=' ? 1 : 2;
            open = null;
            continue;
        }
        const quote = /^ {0,3}> ?(.*)$/.exec(line);
        if (quote) {
            if (open?.kind === 'quote' && quote[1].trim()) {
                open.text = continueLine(open.text, quote[1]);
            } else if (quote[1].trim()) {
                open = { kind: 'quote', text: quote[1] };
                blocks.push(open);
            } else {
                open = null;
            }
            continue;
        }
        if (line.includes('|') && isDelimiterRow(lines[i + 1] ?? '')) {
            const rows = [cells(line)];
            i++;
            while (i + 1 < lines.length && lines[i + 1].includes('|') && lines[i + 1].trim()) {
                rows.push(cells(lines[++i]));
            }
            const width = Math.min(rows[0].length, 30);
            for (let from = 0; from < rows.length; from += 200) {
                add('table', { table: { rows: rows.slice(from, from + 200).map(row => Array.from({ length: width }, (_, c) => inline(row[c] ?? ''))), ...(from === 0 ? { header: true } : {}) } });
            }
            open = null;
            continue;
        }
        if (/^ {4}/.test(line) && !open && indents.length === 0) {
            const body = [line.slice(4)];
            while (i + 1 < lines.length && (/^ {4}/.test(lines[i + 1]) || (lines[i + 1].trim() === '' && /^ {4}/.test(lines[i + 2] ?? '')))) {
                body.push(lines[++i].slice(4));
            }
            add('code', { text: [{ text: body.join('\n') }] });
            continue;
        }
        const image = /^ {0,3}!\[((?:[^\]\\]|\\.)*)\]\(\s*(?:<([^<>\s]+)>|([^\s)<>]+))(?:\s+["'(][^)]*["')])?\s*\) *$/.exec(line);
        if (image && !open && isImage(image[2] ?? image[3])) {
            add('image', { image: { source: image[2] ?? image[3], ...(image[1] ? { alt: image[1].replace(/\\([!-/:-@[-`{-~])/g, '$1').slice(0, MAX_ALT) } : {}) } });
            continue;
        }
        if (open) {
            open.text = continueLine(open.text, line.trimStart());
        } else {
            open = { kind: 'paragraph', text: line.trimStart() };
            blocks.push(open);
        }
    }
    // Lines were gathered as text first, since emphasis can run across them.
    return blocks.map(block => typeof block.text === 'string' ? newBlock(block.kind, { ...block, id: undefined, text: inline(block.text.trimEnd()) }) : block);
}

// A line ending in two spaces or a backslash breaks there; otherwise the next one carries on.
function continueLine(text, next) {
    return `${text}${/( {2}|\\)$/.test(text) ? '\n' : ' '}${next}`;
}

function readReferences(lines) {
    const found = new Map();
    let fenced = false;
    for (let i = 0; i < lines.length; i++) {
        fenced = /^ {0,3}(```|~~~)/.test(lines[i]) ? !fenced : fenced;
        const match = fenced ? null : /^ {0,3}\[([^\]]+)\]:\s*<?([^\s>]+)>?(?:\s+["'(].*["')])?\s*$/.exec(lines[i]);
        if (match) {
            found.set(match[1].toLowerCase(), match[2]);
            lines[i] = '';
        }
    }
    return found;
}

function isDelimiterRow(line) {
    return line.includes('-') && line.includes('|') && /^[\s|:-]+$/.test(line) && cells(line).every(cell => /^:?-+:?$/.test(cell));
}

function cells(line) {
    const row = line.trim().replace(/^\|/, '').replace(/(?<!\\)\|$/, '');
    return row.split(/(?<!\\)\|/).map(cell => cell.trim().replace(/\\\|/g, '|'));
}

const CLOSERS = [['***', { bold: true, italic: true }], ['___', { bold: true, italic: true }], ['**', { bold: true }], ['__', { bold: true }], ['~~', { strike: true }], ['*', { italic: true }], ['_', { italic: true }]];

export function readInline(text, references = new Map(), depth = 0) {
    const runs = [];
    // Markers known to have nothing to close them from here on, so each isn't looked for again.
    const unclosed = new Set();
    let buffer = '';
    const flush = () => {
        if (buffer) {
            runs.push({ text: buffer });
            buffer = '';
        }
    };
    const add = (inner, changes) => {
        flush();
        runs.push(...inner.map(run => withFormat(run, changes)));
    };
    for (let i = 0; i < text.length;) {
        const rest = text.slice(i);
        if (rest.startsWith(SEPARATOR)) {
            i += SEPARATOR.length;
            continue;
        }
        const escaped = /^\\([!-/:-@[-`{-~])/.exec(rest);
        if (escaped) {
            buffer += escaped[1];
            i += 2;
            continue;
        }
        if (rest.startsWith('\\\n') || /^ {2,}\n/.test(rest)) {
            buffer += '\n';
            i += rest.indexOf('\n') + 1;
            continue;
        }
        const fence = /^`*/.exec(rest)[0];
        const code = fence && !unclosed.has(fence) ? /^(`+)(?!`)([\s\S]*?[^`])\1(?!`)/.exec(rest) : null;
        if (fence && !code) {
            unclosed.add(fence);
        }
        if (code) {
            const inner = code[2].replace(/\n/g, ' ');
            add([{ text: /^ .*\S.* $/.test(inner) ? inner.slice(1, -1) : inner }], { code: true });
            i += code[0].length;
            continue;
        }
        const address = /^<((?:https?:\/\/|mailto:)[^\s<>]+|[^\s<>@]+@[^\s<>@]+\.[^\s<>@]+)>/i.exec(rest) ?? (i === 0 || /[\s(]/.test(text[i - 1]) ? /^(https?:\/\/[^\s<>()]+[^\s<>().,;:!?'"])/i.exec(rest) : null);
        if (address) {
            const link = address[1].includes('@') && !address[1].includes(':') ? `mailto:${address[1]}` : address[1];
            add([{ text: address[1] }], isLink(link) ? { link } : {});
            i += address[0].length;
            continue;
        }
        const link = depth < MAX_NESTING ? readLink(rest, references) : null;
        if (link) {
            const inner = link.image ? [{ text: link.label }] : readInline(link.label, references, depth + 1);
            add(inner.length > 0 ? inner : [{ text: link.url }], isLink(link.url) ? { link: link.url } : {});
            i += link.length;
            continue;
        }
        const closer = depth < MAX_NESTING ? CLOSERS.find(([marker]) => rest.startsWith(marker)) : null;
        if (closer) {
            const [marker, marks] = closer;
            const end = findCloser(text, i, marker, unclosed);
            if (end > 0) {
                add(readInline(text.slice(i + marker.length, end), references, depth + 1), marks);
                i = end + marker.length;
                continue;
            }
            buffer += marker;
            i += marker.length;
            continue;
        }
        buffer += text[i++];
    }
    flush();
    return join(runs);
}

function findCloser(text, start, marker, unclosed) {
    const from = start + marker.length;
    const isWord = char => char !== undefined && /[\p{L}\p{N}]/u.test(char);
    if (unclosed.has(marker) || !text[from] || /\s/.test(text[from]) || (marker[0] === '_' && isWord(text[start - 1]))) {
        return -1;
    }
    for (let i = from; i <= text.length - marker.length; i++) {
        if (text[i] === '\\') {
            i++;
            continue;
        }
        if (text[i] === '`') {
            const close = text.indexOf('`', i + 1);
            i = close > 0 ? close : i;
            continue;
        }
        if (i === from || !text.startsWith(marker, i) || /\s/.test(text[i - 1]) || (marker[0] === '_' && isWord(text[i + marker.length]))) {
            continue;
        }
        // A longer run of the same character belongs to the emphasis inside, unless it closes both.
        let length = marker.length;
        while (text[i + length] === marker[0]) {
            length++;
        }
        if (marker.length === 1 && length === 2) {
            i++;
            continue;
        }
        return i + length - marker.length;
    }
    unclosed.add(marker);
    return -1;
}

function readLink(text, references) {
    const match = /^(!?)\[((?:[^[\]\\]|\\.|\[(?:[^[\]\\]|\\.)*\])*)\]/.exec(text);
    if (!match) {
        return null;
    }
    const after = text.slice(match[0].length);
    const target = /^\(\s*(?:<([^<>\s]*)>|((?:[^\s()<>]|\([^\s()]*\))*))(?:\s+(?:"[^"]*"|'[^']*'|\([^)]*\)))?\s*\)/.exec(after);
    if (target) {
        return { label: match[2], url: target[1] ?? target[2], image: match[1] === '!', length: match[0].length + target[0].length };
    }
    const named = /^\[([^\]]*)\]/.exec(after);
    const url = references.get((named?.[1] || match[2]).toLowerCase());
    return url ? { label: match[2], url, image: match[1] === '!', length: match[0].length + (named?.[0].length ?? 0) } : null;
}

/** Blocks as Markdown. Underlining, alignment, image widths, spaces before a line and line breaks in tables have no equivalent and are left out. */
export function toMarkdown(blocks) {
    const parts = [];
    const numbers = [];
    blocks.forEach((block, i) => {
        const isItem = block.kind === 'listItem';
        if (!isItem) {
            numbers.length = 0;
        }
        const text = writeBlock(block, numbers);
        const follows = isItem && blocks[i - 1]?.kind === 'listItem';
        parts.push(i === 0 ? '' : follows ? '\n' : '\n\n', text);
    });
    return `${parts.join('')}\n`;
}

function writeBlock(block, numbers) {
    switch (block.kind) {
        case 'heading': return `${'#'.repeat(block.level)} ${writeInline(block.text).replace(/\\?\n/g, ' ').replace(/#(\s*)$/, '\\#$1')}`;
        case 'quote': return writeInline(block.text).split('\n').map(line => `> ${line}`).join('\n');
        case 'code': {
            const text = textOf(block.text);
            const fence = '`'.repeat(Math.max(3, ...[...text.matchAll(/`+/g)].map(match => match[0].length + 1)));
            return `${fence}\n${text}\n${fence}`;
        }
        case 'divider': return '---';
        case 'image': return `![${(block.image.alt ?? '').replace(/([[\]\\])/g, '\\$1').replace(/\n/g, ' ')}](<${block.image.source}>)`;
        case 'table': return writeTable(block.table);
        case 'listItem': {
            const level = block.level ?? 0;
            numbers.length = Math.min(numbers.length, level + 1);
            numbers[level] = block.list === 'numbered' ? (numbers[level] ?? 0) + 1 : 0;
            const marker = block.list === 'numbered' ? `${numbers[level]}.` : block.list === 'check' ? `- [${block.checked ? 'x' : ' '}]` : '-';
            const indent = '    '.repeat(level);
            return `${indent}${marker} ${startOfLine(writeInline(block.text)).replace(/\n/g, `\n${indent}    `)}`;
        }
        default: return startOfLine(writeInline(block.text).replace(/^ +/gm, ''));
    }
}

function writeTable({ rows }) {
    // A table's own escape comes off before anything else is read, so each pipe gets one backslash whatever precedes it.
    const cell = runs => writeInline(runs).replace(/\\?\n/g, ' ').split('|').join('\\|');
    const line = cells => `| ${cells.map(cell).join(' | ')} |`;
    return [line(rows[0]), `|${' --- |'.repeat(rows[0].length)}`, ...rows.slice(1).map(line)].join('\n');
}

export function writeInline(runs) {
    let result = '';
    let endsMarked = false;
    for (const run of runs ?? []) {
        // Emphasis can't start or end with a space, so it goes outside the markers.
        const [, before, text, after] = /^(\s*)([\s\S]*?)(\s*)$/.exec(run.text);
        if (!text) {
            result += escapeText(run.text);
            endsMarked = false;
            continue;
        }
        let part;
        if (run.code) {
            const fence = '`'.repeat(Math.max(1, ...[...text.matchAll(/`+/g)].map(match => match[0].length + 1)));
            const pad = text.startsWith('`') || text.endsWith('`') ? ' ' : '';
            part = `${fence}${pad}${text.replace(/\n/g, ' ')}${pad}${fence}`;
        } else {
            part = escapeText(text);
        }
        part = run.strike ? `~~${part}~~` : part;
        part = run.bold && run.italic ? `***${part}***` : run.bold ? `**${part}**` : run.italic ? `*${part}*` : part;
        part = run.link ? `[${part}](<${run.link}>)` : part;
        if (run.link && !before && result.endsWith('!')) {
            result = `${result.slice(0, -1)}\\!`;
        }
        const isMarked = !run.link && (run.code || run.strike || run.bold || run.italic) === true;
        result += endsMarked && isMarked && !before ? SEPARATOR : '';
        endsMarked = isMarked && !after;
        result += `${escapeText(before)}${part}${escapeText(after)}`;
    }
    return result;
}

function escapeText(text) {
    return text.replace(/[\\`*_[\]<~]/g, '\\$&').replace(/\n/g, '\\\n');
}

// What would otherwise be read as a heading, a list, a quote, a rule or a table.
function startOfLine(text) {
    return text.replace(/^( *)([#>+|=-]|\d+[.)])/gm, (match, space, first) => /\d/.test(first) ? `${space}${first.slice(0, -1)}\\${first.at(-1)}` : `${space}\\${first}`);
}

export function looksLikeMarkdown(text) {
    return /^ {0,3}(#{1,6} \S|```|[-*+] \S|\d+[.)] \S|> \S|\|.+\|)/m.test(text) || /\*\*\S[^*\n]*\*\*|\[[^\]\n]+\]\(\S+\)/.test(text);
}
