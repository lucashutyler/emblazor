/** The delimiter that splits the first lines into the same number of columns most often. */
export function detectDelimiter(text) {
    const declared = /^sep=(.)\r?\n/i.exec(text);
    if (declared) {
        return declared[1];
    }
    const sample = text.slice(0, 64 * 1024);
    let best = { delimiter: ',', score: 0 };
    for (const delimiter of [',', ';', '\t', '|']) {
        const widths = [];
        for (const row of rows(sample, delimiter)) {
            widths.push(row.length);
            if (widths.length === 20) {
                break;
            }
        }
        const width = widths[0] ?? 1;
        const score = width > 1 ? widths.filter(w => w === width).length / widths.length * Math.min(width, 50) : 0;
        if (score > best.score) {
            best = { delimiter, score };
        }
    }
    return best.delimiter;
}

/**
 * Yields each row as an array of strings. Quoted fields may hold delimiters, quotes and line breaks. `start` says the
 * text is the beginning of the file. With `more` to come, a row that may not be over is left, and what was read is
 * returned.
 */
export function* rows(text, delimiter = ',', { start = true, more = false } = {}) {
    let position = start ? /^sep=.\r?\n/i.exec(text)?.[0].length ?? 0 : 0;
    let row = [];
    let rowStart = position;
    while (position < text.length) {
        let field;
        if (text[position] === '"') {
            let end = position + 1;
            let pieces = '';
            for (;;) {
                const quote = text.indexOf('"', end);
                if (quote < 0) {
                    pieces += text.slice(end);
                    end = text.length;
                    break;
                }
                pieces += text.slice(end, quote);
                end = quote + 1;
                if (text[end] !== '"') {
                    break;
                }
                pieces += '"';
                end++;
            }
            const rest = nextBreak(text, end, delimiter);
            field = (pieces + text.slice(end, rest)).replace(/\r\n?/g, '\n');
            position = rest;
        } else {
            const end = nextBreak(text, position, delimiter);
            field = text.slice(position, end);
            position = end;
        }
        row.push(field);
        if (text[position] === delimiter) {
            position++;
            if (position < text.length) {
                continue;
            }
            row.push('');
        }
        if (more && (position >= text.length || (text[position] === '\r' && position + 1 === text.length))) {
            return rowStart;
        }
        yield row;
        row = [];
        position += text[position] === '\r' && text[position + 1] === '\n' ? 2 : 1;
        rowStart = position;
    }
    return rowStart;
}

function nextBreak(text, from, delimiter) {
    for (let i = from; i < text.length; i++) {
        const character = text[i];
        if (character === delimiter || character === '\n' || character === '\r') {
            return i;
        }
    }
    return text.length;
}

/** The same rules as the grid's export: what a spreadsheet would run as a formula gets an apostrophe. A number can't be one, however it is written. */
export function field(value, isNumber = false) {
    let text = String(value ?? '');
    if (!isNumber && /^[=+\-@\t\r]/.test(text) && !/^-?\d+(\.\d+)?$/.test(text)) {
        text = `'${text}`;
    }
    return /[",\r\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}
