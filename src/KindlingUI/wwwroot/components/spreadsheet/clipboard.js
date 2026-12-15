import { rows as csvRows } from './csv.js';

export const MARKER = 'data-kindling-copy';

/**
 * A pasted HTML table as rows of `{ text, f, s }`, or null when there isn't one. The markup is parsed in a document that
 * never runs or loads anything, and only text and known formats are taken from it.
 */
export function readHtml(html, parser = new DOMParser()) {
    const page = parser.parseFromString(html, 'text/html');
    const table = page.querySelector('table');
    if (!table) {
        return null;
    }
    const grid = [];
    const styles = readStyles(page);
    [...table.rows].forEach((row, y) => {
        grid[y] ??= [];
        let x = 0;
        for (const cell of row.cells) {
            while (grid[y][x]) {
                x++;
            }
            const content = { text: textOf(cell), ...rawValue(cell) };
            const format = formatOf(cell, styles);
            if (format) {
                content.s = format;
            }
            // A merged cell's value belongs to its first cell; the rest are blank.
            for (let dy = 0; dy < Math.min(cell.rowSpan || 1, table.rows.length - y); dy++) {
                grid[y + dy] ??= [];
                for (let dx = 0; dx < Math.min(cell.colSpan || 1, 1000); dx++) {
                    grid[y + dy][x + dx] = dy === 0 && dx === 0 ? content : { text: '' };
                }
            }
            x += cell.colSpan || 1;
        }
    });
    return rectangular(grid);
}

export function readText(text) {
    const grid = [...csvRows(text, text.includes('\t') || !/^[^\n]*,[^\n]*\r?\n[^\n]*,/.test(text) ? '\t' : ',')].map(row => row.map(value => ({ text: value })));
    return rectangular(grid.length === 0 ? [[{ text: '' }]] : grid);
}

function rectangular(grid) {
    const width = Math.max(...grid.map(row => row.length));
    return grid.map(row => Array.from({ length: width }, (_, i) => row[i] ?? { text: '' }));
}

function textOf(cell) {
    const copy = cell.cloneNode(true);
    copy.querySelectorAll('br').forEach(br => br.replaceWith('\n'));
    copy.querySelectorAll('style, script').forEach(element => element.remove());
    return copy.textContent.replace(/[^\S\n]+/g, ' ').replace(/ ?\n ?/g, '\n').replace(/^\s+|\s+$/g, '');
}

/** Excel, Google Sheets and LibreOffice each put the unformatted value somewhere else. */
function rawValue(cell) {
    const excel = cell.getAttribute('x:num');
    const office = cell.getAttribute('sdval');
    const formula = cell.getAttribute('data-sheets-formula');
    const found = {};
    if (excel || office) {
        found.v = Number(excel || office);
    } else if (cell.dataset.sheetsValue) {
        try {
            const { 2: string, 3: number, 4: boolean } = JSON.parse(cell.dataset.sheetsValue);
            const value = number ?? string ?? (boolean === undefined ? undefined : Boolean(boolean));
            if (['number', 'string', 'boolean'].includes(typeof value)) {
                found.v = value;
            }
        } catch {
            // Not Google's own data; the text is used.
        }
    }
    const a1 = cell.getAttribute('x:fmla');
    if (a1?.startsWith('=')) {
        found.f = a1;
    } else if (formula?.startsWith('=')) {
        found.r1c1 = formula;
    }
    if (Number.isNaN(found.v)) {
        delete found.v;
    }
    return found;
}

/** `=SUM(R[-2]C[0]:R[-1]C[0])` for a cell at a position, as `=SUM(B1:B2)`. */
export function fromR1C1(formula, row, column, columnName) {
    return formula.replace(/"(?:[^"]|"")*"|\bR(?:\[(-?\d+)\]|(\d+))?C(?:\[(-?\d+)\]|(\d+))?(?![\w(])/g, (match, rowOffset, fixedRow, columnOffset, fixedColumn) => {
        if (match.startsWith('"')) {
            return match;
        }
        const y = fixedRow ? Number(fixedRow) - 1 : row + Number(rowOffset ?? 0);
        const x = fixedColumn ? Number(fixedColumn) - 1 : column + Number(columnOffset ?? 0);
        return x < 0 || y < 0 ? '#REF!' : `${fixedColumn ? '$' : ''}${columnName(x)}${fixedRow ? '$' : ''}${y + 1}`;
    });
}

// Excel keeps its formats in a style sheet, by class.
function readStyles(page) {
    const styles = new Map();
    for (const [, name, body] of [...page.querySelectorAll('style')].map(style => style.textContent).join('\n').matchAll(/\.([\w-]+)\s*\{([^}]*)\}/g)) {
        styles.set(name, (styles.get(name) ?? '') + body);
    }
    return styles;
}

function formatOf(cell, styles) {
    const css = `${[...cell.classList].map(name => styles.get(name) ?? '').join(';')};${cell.getAttribute('style') ?? ''}`.toLowerCase();
    const value = property => [...css.matchAll(new RegExp(`(?:^|[;\\s])${property}\\s*:\\s*([^;]+)`, 'g'))].pop()?.[1].trim();
    const weight = value('font-weight');
    const format = {
        bold: cell.tagName === 'TH' || weight === 'bold' || Number(weight) >= 600 || cell.querySelector('b, strong') !== null,
        italic: value('font-style') === 'italic' || cell.querySelector('i, em') !== null,
        underline: /underline/.test(value('text-decoration(?:-line)?') ?? '') || cell.querySelector('u') !== null,
    };
    const align = value('text-align') ?? cell.getAttribute('align')?.toLowerCase();
    const result = Object.fromEntries(Object.entries(format).filter(([, on]) => on));
    if (['left', 'center', 'right'].includes(align)) {
        result.align = align;
    }
    const color = hex(value('color'));
    const fill = hex(value('background-color') ?? value('background'));
    if (color && color !== '#000000') {
        result.color = color;
    }
    if (fill && fill !== '#ffffff') {
        result.fill = fill;
    }
    return Object.keys(result).length > 0 ? result : null;
}

function hex(color) {
    const short = /^#([0-9a-f])([0-9a-f])([0-9a-f])$/.exec(color ?? '');
    if (short) {
        return `#${short.slice(1).map(digit => digit + digit).join('')}`;
    }
    if (/^#[0-9a-f]{6}$/.test(color ?? '')) {
        return color;
    }
    const rgb = /^rgba?\(\s*(\d+)[\s,]+(\d+)[\s,]+(\d+)/.exec(color ?? '');
    return rgb ? `#${rgb.slice(1, 4).map(part => Math.min(255, Number(part)).toString(16).padStart(2, '0')).join('')}` : null;
}

/** The clipboard formats for a copied block of `{ cell, text }`: tab-separated text and an HTML table. */
export function write(grid, id) {
    const text = grid.map(row => row.map(({ text: value }) => /[\t\n\r"]/.test(value) ? `"${value.replaceAll('"', '""')}"` : value).join('\t')).join('\n');
    const body = grid.map(row => `<tr>${row.map(({ cell, text: value }) => `<td${styleOf(cell?.s)}${typeof cell?.v === 'number' ? ` x:num="${cell.v}"` : ''}>${encode(value).replaceAll('\n', '<br>')}</td>`).join('')}</tr>`).join('');
    return { text, html: `<table ${MARKER}="${id}"><tbody>${body}</tbody></table>` };
}

function styleOf(format) {
    if (!format) {
        return '';
    }
    const rules = [
        format.bold && 'font-weight:bold', format.italic && 'font-style:italic', format.underline && 'text-decoration:underline',
        format.align && `text-align:${format.align}`, format.color && `color:${format.color}`, format.fill && `background-color:${format.fill}`,
    ].filter(Boolean);
    return rules.length > 0 ? ` style="${rules.join(';')}"` : '';
}

const encode = text => text.replace(/[&<>"]/g, character => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[character]);
