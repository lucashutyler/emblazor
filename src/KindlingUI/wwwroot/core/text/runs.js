/** Text as runs, `{ text, bold?, italic?, underline?, strike?, code?, link? }`. Nothing here changes its arguments. */
export const MARKS = ['bold', 'italic', 'underline', 'strike', 'code'];

const FORMATS = [...MARKS, 'link'];

export function textOf(runs) {
    return (runs ?? []).map(run => run.text).join('');
}

export function lengthOf(runs) {
    return (runs ?? []).reduce((sum, run) => sum + run.text.length, 0);
}

/** Joins neighbours in the same format and drops empty runs. */
export function join(...lists) {
    const result = [];
    for (const run of lists.flat()) {
        const last = result.at(-1);
        if (!run?.text) {
            continue;
        }
        if (last && FORMATS.every(format => (last[format] || undefined) === (run[format] || undefined))) {
            result[result.length - 1] = { ...last, text: last.text + run.text };
        } else {
            result.push(run);
        }
    }
    return result;
}

export function slice(runs, from, to = Infinity) {
    const result = [];
    let at = 0;
    for (const run of runs ?? []) {
        const text = run.text.slice(Math.max(0, from - at), Math.max(0, to - at));
        if (text) {
            result.push({ ...run, text });
        }
        at += run.text.length;
    }
    return result;
}

export function splice(runs, from, to, inserted = []) {
    return join(slice(runs, 0, from), inserted, slice(runs, to));
}

/** Sets or, with undefined, clears formats between two offsets. */
export function format(runs, from, to, changes) {
    return join(slice(runs, 0, from), slice(runs, from, to).map(run => withFormat(run, changes)), slice(runs, to));
}

export function withFormat(run, changes) {
    const result = { ...run, ...changes };
    for (const name of FORMATS) {
        if (!result[name]) {
            delete result[name];
        }
    }
    return result;
}

/** The format text typed at an offset takes: that of the character before it. A link isn't continued past its end. */
export function formatAt(runs, offset) {
    const before = slice(runs, Math.max(0, offset - 1), Math.max(1, offset))[0];
    if (!before) {
        return {};
    }
    const { text, ...found } = before;
    if (found.link && slice(runs, offset, offset + 1)[0]?.link !== found.link) {
        delete found.link;
    }
    return found;
}

export function plain(text, marks = {}) {
    return text ? [{ text, ...marks }] : [];
}
