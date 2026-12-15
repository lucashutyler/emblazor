// Formulas are stored with references by id, {column.row}, so that they survive rows and columns moving. $ marks a part
// that stays put when the formula is copied, sheet! names another sheet, and * stands for a whole column.
const STORED = /"(?:[^"]|"")*"|\{(?:([\w-]+)!)?(\$?)([\w-]+)\.(\$?)([\w-]+|\*)\}/g;
const SHEET = `(?:('(?:[^']|'')+'|[\\p{L}_][\\p{L}\\p{N}_.]*)!)?`;
const SHOWN = new RegExp(`"(?:[^"]|"")*"|(?<![\\p{L}\\p{N}_.$])${SHEET}(?:(\\$?)([A-Za-z]{1,3})(\\$?)([0-9]{1,8})|(\\$?)([A-Za-z]{1,3}):(\\$?)([A-Za-z]{1,3}))(?![\\p{L}\\p{N}_(.])`, 'gu');

export function columnName(index) {
    let name = '';
    for (let i = index + 1; i > 0; i = Math.floor((i - 1) / 26)) {
        name = String.fromCharCode(65 + (i - 1) % 26) + name;
    }
    return name;
}

export function columnIndex(name) {
    return [...name.toUpperCase()].reduce((index, letter) => index * 26 + letter.charCodeAt(0) - 64, 0) - 1;
}

// In Two!A1:A3 and its stored form, the second end is on the sheet that the first names.
function rangeSheets(formula) {
    let last = { end: 0, sheet: null };
    return (named, offset, match) => {
        const sheet = named ?? (formula.slice(last.end, offset).trim() === ':' ? last.sheet : null);
        last = { end: offset + match.length, sheet };
        return sheet;
    };
}

function quoteSheet(name) {
    return /^[\p{L}_][\p{L}\p{N}_.]*$/u.test(name) ? name : `'${name.replaceAll("'", "''")}'`;
}

/** `=SUM({c2.r1}:{c2.r9})` as `=SUM(B1:B9)`, by where those rows and columns are now. */
export function toShown(formula, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return formula.replace(STORED, (match, sheetId, fixedColumn, column, fixedRow, row, offset) => {
        if (column === undefined) {
            return match;
        }
        const on = sheetOf(sheetId, offset, match);
        const target = on ? model.sheet(on) : sheet;
        const x = target?.columnIndexes.get(column);
        const y = row === '*' ? '' : target?.positionOf(row);
        if (x === undefined || y === null || y === undefined) {
            return '#REF!';
        }
        return `${sheetId ? `${quoteSheet(target.name)}!` : ''}${fixedColumn}${columnName(x)}${row === '*' ? '' : fixedRow + (y + 1)}`;
    });
}

/** The cells a typed formula names, as `[{ sheet, column, row }]` with positions, so they can be given ids first. */
export function shownReferences(formula, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return [...formula.matchAll(SHOWN)]
        .filter(match => match[5] !== undefined)
        .map(match => ({ match, on: sheetOf(match[1], match.index, match[0]) }))
        .map(({ match, on }) => ({ sheet: on ? model.sheetNamed(unquote(on)) : sheet, column: columnIndex(match[3]), row: Number(match[5]) - 1 }));
}

/** The last column that each reference in a typed formula names, whole columns included. */
export function shownColumns(formula, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return [...formula.matchAll(SHOWN)]
        .filter(match => match[3] !== undefined || match[7] !== undefined)
        .map(match => ({ match, on: sheetOf(match[1], match.index, match[0]) }))
        .map(({ match, on }) => ({ sheet: on ? model.sheetNamed(unquote(on)) : sheet, column: match[3] ? columnIndex(match[3]) : Math.max(columnIndex(match[7]), columnIndex(match[9])) }));
}

function unquote(name) {
    return name.startsWith("'") ? name.slice(1, -1).replaceAll("''", "'") : name;
}

/** `=SUM(B1:B9)` with ids instead of names. What doesn't exist becomes `#REF!`. */
export function toStored(formula, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return formula.replace(SHOWN, (match, sheetName, fixedColumn, column, fixedRow, row, fixedFirst, first, fixedLast, last, offset) => {
        if (column === undefined && first === undefined) {
            return match;
        }
        const on = sheetOf(sheetName, offset, match);
        const target = on ? model.sheetNamed(unquote(on)) : sheet;
        const prefix = sheetName ? `${target?.id}!` : '';
        if (first !== undefined) {
            const from = target?.columns[columnIndex(first)];
            const to = target?.columns[columnIndex(last)];
            return from && to ? `{${prefix}${fixedFirst}${from.id}.*}:{${prefix}${fixedLast}${to.id}.*}` : '#REF!';
        }
        const x = target?.columns[columnIndex(column)];
        const y = target?.at(Number(row) - 1);
        return x && y ? `{${prefix}${fixedColumn}${x.id}.${fixedRow}${y.id}}` : '#REF!';
    });
}

/** The positions a copied formula will refer to, so those rows can be loaded or created first. */
export function shiftedReferences(formula, rows, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return [...formula.matchAll(STORED)]
        .filter(match => match[3] !== undefined)
        .map(match => ({ match, on: sheetOf(match[1], match.index, match[0]) }))
        .filter(({ match }) => match[5] !== '*' && !match[4])
        .map(({ match, on }) => {
            const target = on ? model.sheet(on) : sheet;
            return { sheet: target, row: (target?.positionOf(match[5]) ?? NaN) + rows };
        })
        .filter(({ row }) => row >= 0);
}

/** The columns a copied formula will refer to, as `shiftedReferences` has the rows. */
export function shiftedColumns(formula, columns, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return [...formula.matchAll(STORED)]
        .filter(match => match[3] !== undefined)
        .map(match => ({ match, on: sheetOf(match[1], match.index, match[0]) }))
        .filter(({ match }) => !match[2])
        .map(({ match, on }) => {
            const target = on ? model.sheet(on) : sheet;
            return { sheet: target, column: (target?.columnIndexes.get(match[3]) ?? NaN) + columns };
        });
}

/** A formula as it reads after being copied some rows down and columns right. */
export function shift(formula, rows, columns, model, sheet) {
    const sheetOf = rangeSheets(formula);
    return formula.replace(STORED, (match, sheetId, fixedColumn, column, fixedRow, row, offset) => {
        if (column === undefined) {
            return match;
        }
        const on = sheetOf(sheetId, offset, match);
        const target = on ? model.sheet(on) : sheet;
        const y = target?.positionOf(row) ?? NaN;
        const x = target?.columnIndexes.get(column);
        const movedColumn = fixedColumn ? column : target?.columns[x + columns]?.id;
        const movedRow = fixedRow || row === '*' ? row : target?.at(y + rows)?.id;
        return movedColumn && movedRow ? `{${sheetId ? `${sheetId}!` : ''}${fixedColumn}${movedColumn}.${fixedRow}${movedRow}}` : '#REF!';
    });
}

/**
 * A formula after cells have moved: `moved` has `{ sheet, row, column }` for each `sheet/row/column` that did. `from` is
 * the sheet the formula is on and `to` the one it goes to. A range follows to another sheet only with both its ends.
 */
export function followMoved(formula, moved, from, to = from) {
    const reference = /\{(?:([\w-]+)!)?(\$?)([\w-]+)\.(\$?)([\w-]+|\*)\}/;
    const unit = new RegExp(`"(?:[^"]|"")*"|${reference.source}(?:\\s*:\\s*${reference.source})?`, 'g');
    return formula.replace(unit, (match, s1, fc1, c1, fr1, r1, s2, fc2, c2, fr2, r2) => {
        if (c1 === undefined) {
            return match;
        }
        const sheet = s1 ?? from;
        const ends = [{ sheet, column: c1, row: r1 }, ...(c2 === undefined ? [] : [{ sheet: s2 ?? sheet, column: c2, row: r2 }])];
        const next = ends.map(end => moved.get(`${end.sheet}/${end.row}/${end.column}`) ?? end);
        const [first, last] = next.every(end => end.sheet === next[0].sheet) ? next : ends;
        const start = `{${s1 || first.sheet !== to ? `${first.sheet}!` : ''}${fc1}${first.column}.${fr1}${first.row}}`;
        return last ? `${start}:{${fc2}${last.column}.${fr2}${last.row}}` : start;
    });
}

/** Moves the ends of ranges off rows or columns about to be deleted, so `=SUM(B1:B9)` outlives row 9. */
export function shrinkRanges(formula, sheet, deletedRows, deletedColumns, isOwnSheet) {
    const ends = /\{(?:([\w-]+)!)?(\$?)([\w-]+)\.(\$?)([\w-]+|\*)\}:\{(?:([\w-]+)!)?(\$?)([\w-]+)\.(\$?)([\w-]+|\*)\}/g;
    return formula.replace(ends, (match, s1, fc1, c1, fr1, r1, s2, fc2, c2, fr2, r2) => {
        if (s1 ? s1 !== sheet.id : !isOwnSheet) {
            return match;
        }
        const forward = (sheet.positionOf(r1) ?? 0) <= (sheet.positionOf(r2) ?? 0);
        const rows = r1 === '*' ? [r1, r2] : shrink(sheet.positionOf(r1), sheet.positionOf(r2), p => sheet.at(p)?.id, deletedRows, forward);
        const columns = shrink(sheet.columnIndexes.get(c1), sheet.columnIndexes.get(c2), x => sheet.columns[x]?.id, deletedColumns, true);
        if (!rows || !columns) {
            return match;
        }
        const prefix = s1 ? `${s1}!` : '';
        return `{${prefix}${fc1}${columns[0]}.${fr1}${rows[0]}}:{${s2 ? `${s2}!` : ''}${fc2}${columns[1]}.${fr2}${rows[1]}}`;
    });
}

function shrink(from, to, idAt, deleted, forward) {
    const step = forward ? 1 : -1;
    while (deleted.has(idAt(from)) && from !== to) {
        from += step;
    }
    while (deleted.has(idAt(to)) && from !== to) {
        to -= step;
    }
    return deleted.has(idAt(from)) || !idAt(from) || !idAt(to) ? null : [idAt(from), idAt(to)];
}

export { STORED };
