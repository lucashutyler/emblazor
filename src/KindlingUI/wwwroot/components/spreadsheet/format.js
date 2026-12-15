import { fromSerial, toSerial } from './formula.js';

const formatters = new Map();

function intl(language, options) {
    const key = language + JSON.stringify(options);
    if (!formatters.has(key)) {
        formatters.set(key, new Intl.NumberFormat(language || undefined, options));
    }
    return formatters.get(key);
}

/** How numbers, dates and money look and are typed in the page's language. */
export class CellFormat {
    constructor(language, currency) {
        this.language = language;
        this.currency = currency || null;
        const parts = intl(language, { minimumFractionDigits: 1, useGrouping: true }).formatToParts(-12345.6);
        this.decimal = parts.find(part => part.type === 'decimal')?.value ?? '.';
        this.group = parts.find(part => part.type === 'group')?.value ?? ',';
        this.date = new Intl.DateTimeFormat(language || undefined, { timeZone: 'UTC' });
        this.dateOrder = this.date.formatToParts(0).map(part => part.type).filter(type => ['year', 'month', 'day'].includes(type));
        this.symbol = this.currency ? intl(language, { style: 'currency', currency: this.currency }).formatToParts(0).find(part => part.type === 'currency').value : null;
    }

    /** A cell's text. Keep in step with SheetCellText.cs. */
    display(cell) {
        if (!cell) {
            return '';
        }
        if (cell.e) {
            return cell.e;
        }
        const value = cell.v ?? null;
        if (typeof value === 'number') {
            return this.#number(value, cell.s);
        }
        return value === null ? '' : typeof value === 'boolean' ? (value ? 'TRUE' : 'FALSE') : value;
    }

    #number(value, format) {
        const decimals = format?.decimals ?? null;
        const digits = fallback => ({ minimumFractionDigits: decimals ?? fallback, maximumFractionDigits: decimals ?? fallback });
        switch (format?.number) {
            case 'number': return intl(this.language, digits(2)).format(value);
            case 'percent': return intl(this.language, { style: 'percent', ...digits(0) }).format(value);
            case 'currency':
                return this.currency
                    ? intl(this.language, { style: 'currency', currency: this.currency, ...(decimals === null ? {} : digits(decimals)) }).format(value)
                    : intl(this.language, digits(2)).format(value);
            case 'date':
                return value > 0 && value < 2958466 ? this.date.format(fromSerial(value)) : this.#plain(value);
            default:
                return decimals === null ? this.#general(value) : intl(this.language, { ...digits(decimals), useGrouping: false }).format(value);
        }
    }

    // Ten digits hide what binary fractions leave behind, as in 633.52 - 678.32, without hiding anything typed.
    #general(value) {
        return this.#plain(Number.isInteger(value) || Math.abs(value) >= 1e10 ? value : Number(value.toPrecision(10)));
    }

    #plain(value) {
        return String(Number(value.toPrecision(15))).replace('.', this.decimal);
    }

    /** What the editor shows for a cell that isn't a formula. */
    editable(cell) {
        const value = cell?.v ?? null;
        if (typeof value === 'number') {
            if (cell.s?.number === 'percent') {
                return `${this.#plain(Number((value * 100).toPrecision(15)))}%`;
            }
            return cell.s?.number === 'date' && value > 0 && value < 2958466 ? fromSerial(value).toISOString().slice(0, 10) : this.#plain(value);
        }
        // An apostrophe keeps text that looks like something else as text.
        return typeof value === 'string' && (value.startsWith("'") || value.startsWith('=') || typeof this.parse(value).v !== 'string') ? `'${value}` : this.display(cell);
    }

    /** Typed text as a value, with the format it was typed in when it has one. */
    parse(text) {
        const trimmed = text.trim();
        if (trimmed === '') {
            return { v: text === '' ? null : text };
        }
        if (trimmed.startsWith("'")) {
            return { v: trimmed.slice(1) };
        }
        if (/^(true|false)$/i.test(trimmed)) {
            return { v: trimmed.toLowerCase() === 'true' };
        }
        return this.#parseNumber(trimmed) ?? this.#parseDate(trimmed) ?? { v: text };
    }

    #parseNumber(text) {
        let body = text;
        let format;
        const negative = /^\(.*\)$/.test(body);
        if (negative) {
            body = body.slice(1, -1);
        }
        if (this.symbol && body.includes(this.symbol)) {
            body = body.replace(this.symbol, '').trim();
            format = { number: 'currency' };
        }
        if (body.endsWith('%')) {
            body = body.slice(0, -1).trim();
            format = { number: 'percent' };
        }
        const group = escape(this.group).replace(/\s| | /, '[\\s\\u00a0\\u202f]');
        const decimal = escape(this.decimal);
        const pattern = new RegExp(`^[-+]?(?:\\d{1,3}(?:${group}\\d{3})+|\\d+)?(?:${decimal}\\d*)?(?:[eE][-+]?\\d+)?$`);
        if (!/\d/.test(body) || !pattern.test(body)) {
            return null;
        }
        const grouped = new RegExp(`\\d${group}\\d{3}`).test(body);
        let value = Number(body.replace(new RegExp(group, 'g'), '').replace(this.decimal, '.'));
        if (!Number.isFinite(value) || (negative && value < 0)) {
            return null;
        }
        const decimals = body.match(new RegExp(`${decimal}(\\d+)$`))?.[1].length ?? 0;
        if (format?.number === 'percent') {
            value = Number((value / 100).toPrecision(15));
            format.decimals = decimals;
        } else if (grouped && !format) {
            format = { number: 'number', decimals };
        }
        return { v: negative ? -value : value, ...(format ? { s: format } : {}) };
    }

    #parseDate(text) {
        const iso = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(text);
        const local = iso ? null : /^(\d{1,4})[./-](\d{1,2})[./-](\d{1,4})$/.exec(text.replace(/\.$/, ''));
        if (!iso && !local) {
            return null;
        }
        const parts = iso ? { year: iso[1], month: iso[2], day: iso[3] } : Object.fromEntries(this.dateOrder.map((type, i) => [type, local[i + 1]]));
        const [year, month, day] = [parts.year.length <= 2 ? 2000 + Number(parts.year) : Number(parts.year), Number(parts.month), Number(parts.day)];
        const date = new Date(Date.UTC(year, month - 1, day));
        const isReal = year >= 1900 && date.getUTCMonth() === month - 1 && date.getUTCDate() === day;
        return isReal ? { v: toSerial(year, month - 1, day), s: { number: 'date' } } : null;
    }
}

const escape = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/** A cell's alignment: its own, or the usual one for its kind of value. */
export function alignment(cell) {
    return cell?.s?.align ?? (cell?.e || typeof cell?.v === 'boolean' ? 'center' : typeof cell?.v === 'number' ? 'right' : null);
}
