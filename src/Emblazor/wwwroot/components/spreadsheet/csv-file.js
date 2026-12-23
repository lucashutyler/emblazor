// Apart from csv.js so that only the worker that opens files downloads it.
import { detectDelimiter, rows } from './csv.js';

const HEAD = 256 * 1024;

/**
 * Turns pieces of a file into pieces of text. The encoding is read from the byte-order mark, or from the first bytes
 * that aren't ASCII: UTF-8 and the older Windows encoding agree until then, so nothing has to wait for the whole file.
 */
export async function* decodeStream(chunks) {
    let decoder = null;
    let held = new Uint8Array(0);
    for await (const chunk of chunks) {
        if (decoder) {
            yield decoder.decode(chunk, { stream: true });
            continue;
        }
        held = joined(held, chunk);
        const high = held.findIndex(byte => byte >= 0x80);
        if (high >= 0 && held.length - high < 4) {
            continue;
        }
        if (high < 0) {
            yield new TextDecoder().decode(held);
            held = new Uint8Array(0);
            continue;
        }
        decoder = decoderFor(held);
        yield decoder.decode(held, { stream: true });
    }
    yield decoder ? decoder.decode() : decoderFor(held, true).decode(held);
}

function joined(first, second) {
    const both = new Uint8Array(first.length + second.length);
    both.set(first);
    both.set(second, first.length);
    return both;
}

function decoderFor([...bytes], whole = false) {
    const [a, b] = bytes;
    if (a === 0xff && b === 0xfe) {
        return new TextDecoder('utf-16le');
    }
    if (a === 0xfe && b === 0xff) {
        return new TextDecoder('utf-16be');
    }
    try {
        new TextDecoder('utf-8', { fatal: true }).decode(new Uint8Array(bytes), { stream: !whole });
        return new TextDecoder('utf-8');
    } catch {
        return new TextDecoder('windows-1252');
    }
}

/**
 * Opens a CSV file from its pieces: `head` is its beginning, enough to tell its shape by, and `rows` yields every row
 * as the pieces come in.
 */
export async function openCsv(chunks) {
    const pieces = decodeStream(chunks);
    let head = '';
    while (head.length < HEAD) {
        const { value, done } = await pieces.next();
        if (done) {
            break;
        }
        head += value;
    }
    const delimiter = detectDelimiter(head);
    return { head, delimiter, rows: () => streamedRows(head, pieces, delimiter) };
}

async function* streamedRows(head, pieces, delimiter) {
    let held = head;
    let start = true;
    let wanted = 0;
    const read = function* () {
        const consumed = yield* rows(held, delimiter, { start, more: true });
        held = held.slice(consumed);
        start &&= consumed === 0;
        // A field that runs on and on is only looked through again once there is twice as much of it.
        wanted = consumed === 0 ? held.length * 2 : 0;
    };
    yield* read();
    for await (const piece of pieces) {
        held += piece;
        if (held.length >= wanted) {
            yield* read();
        }
    }
    yield* rows(held, delimiter, { start });
}
