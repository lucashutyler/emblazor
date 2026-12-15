/** Reads the encoding from the byte-order mark, or tells UTF-8 from the older Windows encoding. */
export function decode(bytes) {
    const [a, b, c] = bytes;
    if (a === 0xff && b === 0xfe) {
        return new TextDecoder('utf-16le').decode(bytes);
    }
    if (a === 0xfe && b === 0xff) {
        return new TextDecoder('utf-16be').decode(bytes);
    }
    try {
        return new TextDecoder('utf-8', { fatal: true }).decode(a === 0xef && b === 0xbb && c === 0xbf ? bytes.subarray(3) : bytes);
    } catch {
        return new TextDecoder('windows-1252').decode(bytes);
    }
}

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

/** Yields each row as an array of strings. Quoted fields may hold delimiters, quotes and line breaks. */
export function* rows(text, delimiter = ',') {
    let position = /^sep=.\r?\n/i.exec(text)?.[0].length ?? 0;
    let row = [];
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
        yield row;
        row = [];
        position += text[position] === '\r' && text[position + 1] === '\n' ? 2 : 1;
    }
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
