import { actionForm, fetchRegions, pending, readRegion, sendAction } from '../core/action.js';
import { announce } from '../core/announce.js';
import { confirmAction } from '../core/confirm.js';
import { composing, debounce, setFlag, strings, uid } from '../core/dom.js';
import { fill, localeOrDefault, validationText } from '../core/format.js';
import { latestWins } from '../core/latest.js';
import { morph, parseElement } from '../core/morph.js';
import { follow } from '../core/popover.js';
import { showToast } from '../core/toast.js';


function readNumber(term, { decimal, group, currency, percent }) {
    const isPercent = term.includes(percent);
    let text = term.replaceAll(currency.toLocaleLowerCase(), '').replaceAll(percent, '').replace(/\s/g, '');
    if (group.trim()) {
        text = text.replaceAll(group, '');
    }
    const negative = /^\(.*\)$/.test(text);
    text = text.replace(/[()]/g, '').replace(decimal, '.').replace('−', '-');
    if (!/^[+-]?(\d+(\.\d*)?|\.\d+)$/.test(text)) {
        return null;
    }
    const number = Number(text) * (negative ? -1 : 1);
    return isPercent ? number / 100 : number;
}

// The start of the ISO form of the date or date and time typed, which every time on it starts with too.
function readDate(term, { order }) {
    const match = /^(\d{1,4})\D+(\d{1,2})\D+(\d{1,4})\.?(?:(?:\s+|t)(\d{1,2}):(\d{2})(?::(\d{2}))?\s*(am|pm)?)?$/.exec(term);
    if (!match) {
        return null;
    }
    const [, first, second, third, hour, minute, seconds, half] = match;
    const parts = { [order[0]]: first, [order[1]]: second, [order[2]]: third };
    if (first.length === 4) {
        Object.assign(parts, { y: first, m: second, d: third });
    }
    const year = parts.y.length <= 2 ? Number(parts.y) + (Number(parts.y) < 50 ? 2000 : 1900) : Number(parts.y);
    const two = value => String(value).padStart(2, '0');
    let iso = `${String(year).padStart(4, '0')}-${two(parts.m)}-${two(parts.d)}`;
    if (hour !== undefined) {
        const hours = half ? (Number(hour) % 12) + (half === 'pm' ? 12 : 0) : Number(hour);
        iso += `T${two(hours)}:${minute}${seconds ? `:${seconds}` : ''}`;
    }
    return iso;
}

const PAGE_ROWS = 10;

/**
 * EGrid: client-side sort and filter for loaded rows, server queries that swap in just the grid for paged grids
 * (URL kept in sync either way), inline editing, selection, row actions, column layout (remembered in
 * localStorage) and CSV export.
 */
export function init(root) {
    const form = actionForm(root);
    const table = root.querySelector('[data-e-table]');
    const body = root.querySelector('[data-e-body]');
    const clientMode = root.dataset.eMode === 'client';
    const prefix = root.dataset.eQueryPrefix ?? '';
    const storageKey = `emblazor:grid:${location.pathname}:${root.dataset.eId}`;
    const cleanups = [];
    const running = new Set();
    // Edits the server rejected, kept until the cell is saved or the edit is abandoned.
    const rejected = new WeakMap();
    // A paged grid's selection spans pages the document doesn't hold: whether each row seen so far is selected.
    const chosen = new Map();
    let choosing = Promise.resolve();
    let changes = 0;
    const queueSelection = latestWins();
    // The selection the server last accepted, known from the first report on.
    let confirmed = null;
    let seeded = false;
    let picked = false;
    let editing = null;
    let querying = null;
    let shownUrl = location.href;

    const headers = () => [...table.tHead.rows[0].querySelectorAll('th[data-e-col]')];
    const header = col => table.tHead.rows[0].querySelector(`th[data-e-col="${CSS.escape(col)}"]`);
    const rowsIn = tbody => [...tbody.rows].filter(row => !row.matches('[data-e-empty], [data-e-no-matches]'));
    const dataRows = () => rowsIn(body);
    const cellOf = (row, col) => row.querySelector(`:scope > td[data-e-col="${CSS.escape(col)}"]`);
    const filterInputs = () => [...root.querySelectorAll('[data-e-filter]')];
    const isGrid = () => table.hasAttribute('data-e-grid');
    const reorderable = () => root.hasAttribute('data-e-reorderable');

    // The grid roles promise arrow keys and one tab stop, so they appear only once this module provides them.
    function addGridRoles() {
        if (!isGrid()) {
            return;
        }
        table.setAttribute('role', 'grid');
        if (root.dataset.eSelection === 'multiple') {
            table.setAttribute('aria-multiselectable', 'true');
        }
        if (table.dataset.eGrid === 'readonly') {
            table.setAttribute('aria-readonly', 'true');
        }
        dataRows().forEach(describeRow);
    }

    function describeRow(row) {
        const box = row.querySelector('[data-e-select]');
        if (box) {
            row.setAttribute('aria-selected', String(box.checked));
        }
        if (table.dataset.eGrid === 'editable') {
            for (const cell of row.querySelectorAll(':scope > td[data-e-col]:not([data-e-editable])')) {
                cell.setAttribute('aria-readonly', 'true');
            }
        }
    }

    function revealScriptedControls() {
        for (const element of root.querySelectorAll('[data-e-columns-button], [data-e-export], [data-e-select-all], [data-e-resize]')) {
            element.hidden = false;
        }
        for (const th of headers()) {
            th.draggable = reorderable();
            if (reorderable()) {
                const link = th.querySelector('[data-e-sort-link]');
                if (!link) {
                    th.tabIndex = 0;
                }
                (link ?? th).setAttribute('aria-keyshortcuts', 'Alt+Shift+ArrowLeft Alt+Shift+ArrowRight');
            }
            showWidth(th);
        }
        addGridRoles();
        ensureTabStop();
    }

    // In a role="grid" table one element is in the tab order, and arrow keys reach the rest: cells, row
    // checkboxes and row actions.
    function stops(row) {
        return [...row.querySelectorAll(':scope > [data-e-select-col] [data-e-select], :scope > td[data-e-col]:not([hidden]), '
            + ':scope > [data-e-actions-col] > :is(a[href], button:not(:disabled))')];
    }

    function allStops() {
        return dataRows().flatMap(stops);
    }

    function setTabStop(target, among = allStops()) {
        for (const stop of among) {
            stop.tabIndex = stop === target ? 0 : -1;
        }
    }

    function ensureTabStop() {
        if (!isGrid()) {
            return;
        }
        const among = allStops();
        const reachable = among.filter(stop => !stop.closest('tr').hidden);
        setTabStop(reachable.find(stop => stop.getAttribute('tabindex') === '0') ?? reachable[0], among);
    }

    // ── URL state ──

    function urlWith(changes) {
        const url = new URL(location.href);
        for (const [key, value] of Object.entries(changes)) {
            if (value === null || value === undefined || value === '') {
                url.searchParams.delete(key);
            } else {
                url.searchParams.set(key, value);
            }
        }
        return url;
    }

    function replaceUrl(url) {
        history.replaceState(history.state, '', url);
    }

    // The server renders the rows for the new URL; only this grid comes back, and the URL changes without a load.
    async function query(url) {
        querying?.abort();
        const controller = new AbortController();
        querying = controller;
        replaceUrl(url);
        root.setAttribute('data-pending', '');
        root.setAttribute('aria-busy', 'true');
        const result = await fetchRegions([root], url, { signal: controller.signal, prepare: (_, incoming) => arrangeLike(incoming) });
        if (result.aborted) {
            return;
        }
        querying = null;
        root.removeAttribute('data-pending');
        root.removeAttribute('aria-busy');
        if (result.ok) {
            shownUrl = url.href;
        } else if (location.href === url.href) {
            replaceUrl(shownUrl);
        }
    }

    function isPlainClick(event) {
        return event.button === 0 && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey;
    }

    // ── Sorting (in the browser for loaded rows, through a server query for paged grids) ──

    function sortValue(row, col) {
        const cell = cellOf(row, col);
        if (!cell) {
            return '';
        }
        return cell.dataset.eSort ?? cell.dataset.eText ?? cell.textContent.trim();
    }

    function comparer(type) {
        if (type === 'number') {
            const number = value => (value === '' ? -Infinity : Number.parseFloat(value));
            return (a, b) => number(a) - number(b);
        }
        if (type === 'date') {
            return (a, b) => (a < b ? -1 : a > b ? 1 : 0);
        }
        const language = root.closest('[lang]')?.lang || strings().culture;
        const collator = new Intl.Collator(localeOrDefault(language), { numeric: true, sensitivity: 'base' });
        return (a, b) => collator.compare(a, b);
    }

    function sortRows(col, descending) {
        const compare = comparer(header(col)?.dataset.eSortType);
        const direction = descending ? -1 : 1;
        const rows = dataRows().map(row => ({ row, value: sortValue(row, col) }));
        rows.sort((a, b) => direction * compare(a.value, b.value));
        const anchorRow = body.querySelector('[data-e-no-matches]');
        for (const { row } of rows) {
            body.insertBefore(row, anchorRow);
        }
    }

    function showSort(col, descending) {
        for (const th of headers()) {
            const link = th.querySelector('[data-e-sort-link]');
            if (!link) {
                continue;
            }
            const active = th.dataset.eCol === col;
            if (active) {
                th.setAttribute('aria-sort', descending ? 'descending' : 'ascending');
            } else {
                th.removeAttribute('aria-sort');
            }
            const icon = link.querySelector('[data-e-sort-icon]');
            if (icon) {
                icon.textContent = active ? (descending ? '↓' : '↑') : '↕';
            }
            const next = active && !descending ? `-${th.dataset.eCol}` : th.dataset.eCol;
            link.href = urlWith({ [`${prefix}sort`]: next, [`${prefix}page`]: null }).href;
        }
    }

    function onSortClick(event) {
        const link = event.target.closest('[data-e-sort-link]');
        if (!link || !isPlainClick(event)) {
            return;
        }
        event.preventDefault();
        if (!clientMode) {
            query(new URL(link.href));
            return;
        }
        const th = link.closest('th');
        const descending = th.getAttribute('aria-sort') === 'ascending';
        sortRows(th.dataset.eCol, descending);
        showSort(th.dataset.eCol, descending);
        replaceUrl(urlWith({ [`${prefix}sort`]: descending ? `-${th.dataset.eCol}` : th.dataset.eCol }));
    }

    // ── Filtering ──

    function cellText(row, col) {
        const cell = cellOf(row, col);
        return (cell?.dataset.eText ?? cell?.textContent ?? '').trim().toLocaleLowerCase();
    }

    // Text matches anywhere in the cell. Numbers and dates match the whole value, typed as the cell shows it or
    // as its culture writes it: the rules the server applies to a paged grid.
    function matcher(input) {
        const col = input.dataset.eFilter;
        const term = input.value.trim().toLocaleLowerCase();
        const syntax = input.dataset.eSyntax && JSON.parse(input.dataset.eSyntax);
        if (!syntax) {
            return row => cellText(row, col).includes(term);
        }
        const wanted = syntax.kind === 'number' ? readNumber(term, syntax) : readDate(term, syntax);
        return row => {
            if (cellText(row, col) === term) {
                return true;
            }
            const values = cellOf(row, col)?.dataset.eMatch?.split('|') ?? [];
            if (wanted === null) {
                return false;
            }
            return syntax.kind === 'number'
                ? values.some(value => value !== '' && Math.abs(Number(value) - wanted) <= 1e-9 * Math.max(1, Math.abs(wanted)))
                : values.some(value => value.startsWith(wanted));
        };
    }

    function applyFilters() {
        const terms = filterInputs().filter(input => input.value.trim()).map(matcher);
        let shown = 0;
        const rows = dataRows();
        for (const row of rows) {
            const visible = terms.every(matches => matches(row));
            row.hidden = !visible;
            shown += visible ? 1 : 0;
        }
        const noMatches = body.querySelector('[data-e-no-matches]');
        if (noMatches) {
            noMatches.hidden = shown > 0 || rows.length === 0;
        }
        updateSummary(shown, rows.length);
        ensureTabStop();
    }

    function updateSummary(shown, total) {
        const summary = root.querySelector('[data-e-summary]');
        if (!summary?.dataset.eFormat) {
            return;
        }
        const { eFormat, eFormatOne, eFormatAll, eFormatAllOne } = summary.dataset;
        const format = shown === total ? (total === 1 ? eFormatAllOne : eFormatAll) : (total === 1 ? eFormatOne : eFormat);
        const values = shown === total ? [total] : [shown, total];
        summary.textContent = fill(format, strings().culture, ...values);
    }

    function filterUrl() {
        const changes = { [`${prefix}page`]: null };
        for (const input of filterInputs()) {
            changes[input.name] = input.value.trim();
        }
        return urlWith(changes);
    }

    const queryFilters = debounce(() => query(filterUrl()), 350);

    function onFilterInput(event) {
        const input = event.target.closest('[data-e-filter]');
        if (!input) {
            return;
        }
        if (clientMode) {
            applyFilters();
            replaceUrl(filterUrl());
            return;
        }
        // Half-composed text isn't what's being searched for; the query follows when the composition ends.
        if (event.isComposing) {
            queryFilters.cancel();
            return;
        }
        queryFilters();
    }

    function onFilterSubmit(event) {
        if (!event.target.matches('[data-e-filter-form]')) {
            return;
        }
        event.preventDefault();
        if (!clientMode) {
            queryFilters.cancel();
            query(filterUrl());
        }
    }

    function onPageClick(event) {
        const link = event.target.closest('[data-e-footer] a[href]');
        if (!link || clientMode || !isPlainClick(event)) {
            return;
        }
        event.preventDefault();
        query(new URL(link.href));
    }

    // ── Inline editing ──

    function readEditor(editor) {
        return editor.type === 'checkbox' ? String(editor.checked) : editor.value;
    }

    function displayFor(editor, value) {
        if (editor.type === 'checkbox') {
            return value === 'true' ? strings().yes : strings().no;
        }
        if (editor instanceof HTMLSelectElement) {
            return editor.selectedOptions[0]?.text ?? value;
        }
        if (editor.dataset.eFormat && value !== '') {
            const { locale, ...options } = JSON.parse(editor.dataset.eFormat);
            return new Intl.NumberFormat(locale, options).format(Number(value));
        }
        return value;
    }

    function sortValueFor(editor, value) {
        if (editor.type === 'checkbox') {
            return value === 'true' ? '1' : '0';
        }
        if (editor instanceof HTMLSelectElement) {
            return editor.selectedOptions[0]?.dataset.eSort ?? value;
        }
        return value;
    }

    // An editor can leave the page without being committed, for instance when new rows are swapped in.
    function activeEdit() {
        if (editing && !editing.editor.isConnected) {
            editing = null;
        }
        return editing;
    }

    // The cell holds a bare date when the time is midnight, which a date-time input would show as empty.
    function editorValue(editor, raw) {
        if (editor.type === 'datetime-local' && /^\d{4}-\d\d-\d\d$/.test(raw)) {
            return `${raw}T00:00`;
        }
        return editor.type === 'date' ? raw.slice(0, 10) : raw;
    }

    function setEditorValue(editor, raw) {
        if (editor.type === 'checkbox') {
            editor.checked = raw === 'true';
        } else {
            editor.value = editorValue(editor, raw);
        }
    }

    function startEdit(cell, { initial } = {}) {
        if (activeEdit() || cell.dataset.state === 'pending') {
            return;
        }
        const col = cell.dataset.eCol;
        const editor = root.querySelector(`template[data-e-editor="${CSS.escape(col)}"]`)?.content.firstElementChild.cloneNode(true);
        if (!editor) {
            return;
        }
        const rejection = rejected.get(cell);
        clearCellError(cell);
        setEditorValue(editor, rejection?.value ?? cell.dataset.eValue ?? '');
        // What the input made of the value, so that leaving it alone saves nothing even if it couldn't show it.
        const unchanged = readEditor(editor);
        if (initial !== undefined && editor.type !== 'checkbox') {
            editor.value = initial;
        }

        editing = { cell, row: cell.closest('tr'), col, editor, unchanged, rejection, oldValue: cell.dataset.eValue ?? '', original: [...cell.childNodes] };
        cell.dataset.state = 'editing';
        cell.replaceChildren(editor);
        editor.focus();
        if (initial === undefined && editor.select && editor.type !== 'checkbox') {
            editor.select();
        }
        if (rejection) {
            showEditorError(rejection.message);
        }
    }

    function showCellError(cell, message) {
        let slot = cell.querySelector(':scope > [data-e-editor-message]');
        if (!slot) {
            slot = root.querySelector('template[data-e-editor-error]')?.content.firstElementChild.cloneNode(true);
            if (!slot) {
                return null;
            }
            slot.id = uid(`${root.dataset.eId}-edit-error`);
            cell.append(slot);
        }
        slot.textContent = message;
        setFlag(cell, 'data-invalid', true);
        return slot;
    }

    function clearCellError(cell) {
        cell.querySelector(':scope > [data-e-editor-message]')?.remove();
        setFlag(cell, 'data-invalid', false);
    }

    function showEditorError(message) {
        const { cell, editor } = editing;
        const slot = showCellError(cell, message);
        if (slot) {
            editor.setAttribute('aria-invalid', 'true');
            editor.setAttribute('aria-describedby', slot.id);
        }
    }

    function endEdit(state, nodes) {
        state.cell.replaceChildren(...nodes);
        delete state.cell.dataset.state;
        setFlag(state.cell, 'data-invalid', false);
    }

    function cancelEdit() {
        const state = editing;
        editing = null;
        rejected.delete(state.cell);
        endEdit(state, state.original);
        state.cell.focus();
    }

    async function commitEdit(next) {
        const state = activeEdit();
        if (!state) {
            return;
        }
        const { cell, row, col, editor } = state;
        if (!editor.checkValidity()) {
            showEditorError(validationText(editor, strings()));
            return;
        }
        const value = readEditor(editor);
        editing = null;
        if (value === state.unchanged) {
            endEdit(state, state.original);
            if (state.rejection) {
                showCellError(cell, state.rejection.message);
            }
            (next ?? cell).focus();
            return;
        }
        rejected.delete(cell);

        const templated = cell.hasAttribute('data-e-template');
        const oldSort = cell.dataset.eSort;
        endEdit(state, templated ? state.original : [document.createTextNode(displayFor(editor, value))]);
        cell.dataset.eValue = value;
        const oldMatch = cell.dataset.eMatch;
        if (oldMatch !== undefined) {
            cell.dataset.eMatch = value;
        }
        if (oldSort !== undefined) {
            cell.dataset.eSort = sortValueFor(editor, value);
        }
        cell.dataset.state = 'pending';
        (next ?? cell).focus();

        // A templated cell's new look comes from the server, so it can't be shown without one.
        const result = await pending(cell, sendAction(form, {
            'e.action': 'update',
            'e.key': row.dataset.eKey,
            [`v.${col}`]: value,
            [`o.${col}`]: state.oldValue,
        }, { optimistic: !templated }));
        delete cell.dataset.state;

        if (result.ok) {
            const changed = result.data?.cells ?? {};
            for (const [field, update] of Object.entries(changed)) {
                const target = cellOf(row, field);
                if (!target) {
                    continue;
                }
                rejected.delete(target);
                clearCellError(target);
                if (!target.hasAttribute('data-e-template')) {
                    target.textContent = update.display;
                }
                target.dataset.eValue = update.value ?? '';
                if (target.hasAttribute('data-e-match')) {
                    target.dataset.eMatch = update.value ?? '';
                }
                if (target.hasAttribute('data-e-sort') && update.sort !== null && update.sort !== undefined) {
                    target.dataset.eSort = update.sort;
                }
            }
            if (result.region) {
                swapRow(row, result.region);
            }
            cell.dataset.state = 'saved';
            announce(strings().saved);
            setTimeout(() => cell.dataset.state === 'saved' && delete cell.dataset.state, 1500);
            return;
        }

        endEdit(state, state.original);
        cell.dataset.eValue = state.oldValue;
        if (oldMatch !== undefined) {
            cell.dataset.eMatch = oldMatch;
        }
        if (oldSort !== undefined) {
            cell.dataset.eSort = oldSort;
        }
        if (!result.errors) {
            return;
        }
        const message = (result.errors[col] ?? result.errors[''] ?? Object.values(result.errors).flat()).join(' ');
        if (!cell.isConnected) {
            showToast({ message, level: 'error' });
            return;
        }
        rejected.set(cell, { value, message });
        if (activeEdit()) {
            showCellError(cell, message);
        } else {
            startEdit(cell);
        }
    }

    // ── Rows rendered again by the server ──

    function arrange(row, order) {
        let next = row.querySelector(':scope > [data-e-actions-col]');
        for (const col of [...order].reverse()) {
            const cell = row.querySelector(`:scope > [data-e-col="${CSS.escape(col)}"]`);
            if (!cell) {
                continue;
            }
            // Moving a node drops the focus inside it, so only the ones out of place move.
            if (cell.nextElementSibling !== next) {
                row.insertBefore(cell, next);
            }
            next = cell;
        }
    }

    // The server knows nothing of the columns this browser has hidden, moved or resized, so markup on its way
    // in is given the same layout as what it replaces.
    function arrangeLike(incoming) {
        const current = headers();
        const order = current.map(th => th.dataset.eCol);
        const rows = incoming.matches('tr') ? [incoming] : [...incoming.querySelector('[data-e-table]')?.rows ?? []];
        for (const row of rows) {
            arrange(row, order);
            for (const th of current) {
                const cell = row.querySelector(`:scope > [data-e-col="${CSS.escape(th.dataset.eCol)}"]`);
                if (cell) {
                    cell.hidden = th.hidden;
                    if (cell.tagName === 'TH') {
                        cell.style.width = th.style.width;
                    }
                }
            }
        }
    }

    function swapRow(row, html) {
        const next = parseElement(html);
        arrangeLike(next);
        next.hidden = row.hidden;
        const box = row.querySelector('[data-e-select]');
        const nextBox = next.querySelector('[data-e-select]');
        if (box && nextBox) {
            nextBox.toggleAttribute('checked', box.checked);
            setFlag(next, 'data-selected', box.checked);
        }
        for (const cell of row.querySelectorAll(':scope > td[data-state="pending"]')) {
            cellOf(next, cell.dataset.eCol)?.replaceWith(cell.cloneNode(true));
        }
        const tabStop = isGrid() ? stops(row).findIndex(stop => stop.tabIndex === 0) : -1;
        const hadFocus = row.contains(document.activeElement);

        // An edit of another cell in this row carries on in the new markup.
        let resume = null;
        if (activeEdit()?.row === row) {
            resume = { col: editing.col, value: readEditor(editing.editor) };
            editing = null;
        }
        morph(row, next);
        globalThis.__emblazor?.settle(row);
        if (isGrid()) {
            describeRow(row);
        }

        for (const cell of row.querySelectorAll(':scope > td[data-e-col]')) {
            const rejection = rejected.get(cell);
            if (rejection) {
                showCellError(cell, rejection.message);
            }
        }
        if (isGrid()) {
            const among = stops(row);
            for (const stop of among) {
                stop.tabIndex = -1;
            }
            if (tabStop >= 0 && among.length) {
                setTabStop(among[Math.min(tabStop, among.length - 1)]);
            }
            ensureTabStop();
        }
        // The focused action may be gone or disabled for the row as it is now.
        if (hadFocus && (!row.contains(document.activeElement) || document.activeElement.disabled)) {
            const among = stops(row);
            (among.find(stop => stop.tabIndex === 0) ?? among[0])?.focus();
        }
        if (resume) {
            const cell = cellOf(row, resume.col);
            if (cell) {
                startEdit(cell);
                if (editing) {
                    setEditorValue(editing.editor, resume.value);
                }
            }
        }
    }

    function editableCells() {
        return [...body.querySelectorAll('tr:not([hidden]) > td[data-e-editable]:not([hidden])')];
    }

    function onEditorKeyDown(event) {
        if (!activeEdit() || !editing.cell.contains(event.target)) {
            return;
        }
        // A closed select changes as its keys are pressed, so keyboard choices wait for Enter, Tab or leaving.
        if (editing.editor instanceof HTMLSelectElement && !['Enter', 'Tab', 'Escape', 'Shift'].includes(event.key)) {
            editing.byKeyboard = true;
        }
        if (event.key === 'Escape') {
            event.preventDefault();
            cancelEdit();
        } else if (event.key === 'Enter' && !(editing.editor instanceof HTMLTextAreaElement && !event.ctrlKey && !event.metaKey)) {
            event.preventDefault();
            commitEdit();
        } else if (event.key === 'Tab') {
            event.preventDefault();
            const cells = editableCells();
            const index = cells.indexOf(editing.cell);
            commitEdit(cells[index + (event.shiftKey ? -1 : 1)]);
        }
    }

    function onEditorChange(event) {
        if (editing && event.target === editing.editor && (editing.editor.type === 'checkbox' || editing.editor instanceof HTMLSelectElement && !editing.byKeyboard)) {
            commitEdit();
        }
    }

    function onFocusOut(event) {
        if (editing && event.target === editing.editor && !editing.cell.contains(event.relatedTarget)) {
            commitEdit(event.relatedTarget?.closest?.('td') ? event.relatedTarget : null);
        }
    }

    function onCellDoubleClick(event) {
        const cell = event.target.closest('td[data-e-editable]');
        if (!cell || !body.contains(cell) || cell.dataset.state === 'editing' || event.target.closest('a, button, input, select, textarea')) {
            return;
        }
        startEdit(cell);
    }

    // ── Keyboard navigation (role="grid") ──

    function moveFocus(to) {
        setTabStop(to);
        to.focus();
    }

    // What a stop is, so that moving up or down stays in its column.
    function kindOf(stop) {
        if (stop.matches('[data-e-select]')) {
            return 'select';
        }
        return stop.tagName === 'TD' ? `col:${stop.dataset.eCol}` : `action:${[...stop.parentElement.children].indexOf(stop)}`;
    }

    function onGridKeyDown(event) {
        const current = event.target;
        if (!isGrid() || activeEdit() || !body.contains(current) || event.altKey || event.metaKey) {
            return;
        }
        const row = current.closest('tr');
        const inRow = stops(row);
        const index = inRow.indexOf(current);
        if (index < 0) {
            return;
        }
        const rows = dataRows().filter(r => !r.hidden);
        const rowIndex = rows.indexOf(row);
        const sameColumn = r => {
            if (!r) {
                return null;
            }
            const among = stops(r);
            return among.find(stop => kindOf(stop) === kindOf(current)) ?? among[Math.min(index, among.length - 1)];
        };
        const forward = directionOf(row);
        let target;
        switch (event.key) {
            case 'ArrowRight': target = inRow[index + forward]; break;
            case 'ArrowLeft': target = inRow[index - forward]; break;
            case 'ArrowDown': target = sameColumn(rows[rowIndex + 1]); break;
            case 'ArrowUp': target = sameColumn(rows[rowIndex - 1]); break;
            case 'PageDown': target = sameColumn(rows[Math.min(rowIndex + PAGE_ROWS, rows.length - 1)]); break;
            case 'PageUp': target = sameColumn(rows[Math.max(rowIndex - PAGE_ROWS, 0)]); break;
            case 'Home': target = event.ctrlKey ? stops(rows[0])[0] : inRow[0]; break;
            case 'End': target = event.ctrlKey ? stops(rows.at(-1)).at(-1) : inRow.at(-1); break;
            default:
                onCellTyping(event, current);
                return;
        }
        // Even at an edge: the arrows would otherwise scroll, or pick the next radio button.
        event.preventDefault();
        if (target) {
            moveFocus(target);
        }
    }

    function onCellTyping(event, cell) {
        if (cell.tagName !== 'TD') {
            return;
        }
        if (event.key === ' ') {
            event.preventDefault();
            return;
        }
        if (!cell.hasAttribute('data-e-editable')) {
            return;
        }
        if (event.key === 'Enter' || event.key === 'F2') {
            event.preventDefault();
            startEdit(cell);
        } else if (event.key.length === 1 && !event.ctrlKey) {
            const editor = root.querySelector(`template[data-e-editor="${CSS.escape(cell.dataset.eCol)}"]`)?.content.firstElementChild;
            if (editor && !(editor instanceof HTMLSelectElement) && editor.type !== 'checkbox') {
                event.preventDefault();
                startEdit(cell, { initial: event.key });
            }
        }
    }

    function onStopFocus(event) {
        if (!isGrid() || !body.contains(event.target)) {
            return;
        }
        const row = event.target.closest('tr[data-e-key]');
        if (row && stops(row).includes(event.target)) {
            setTabStop(event.target);
        }
    }

    // ── Selection ──

    function selectionInputs() {
        return [...body.querySelectorAll('[data-e-select]')];
    }

    function showSelection() {
        const inputs = selectionInputs();
        for (const input of inputs) {
            const row = input.closest('tr');
            setFlag(row, 'data-selected', input.checked);
            row.setAttribute('aria-selected', String(input.checked));
        }
        const all = root.querySelector('[data-e-select-all]');
        if (all) {
            const visible = inputs.filter(input => !input.closest('tr').hidden);
            const checked = visible.filter(input => input.checked).length;
            all.checked = visible.length > 0 && checked === visible.length;
            all.indeterminate = checked > 0 && checked < visible.length;
        }
    }

    const single = () => root.dataset.eSelection === 'single';
    const reportsSelection = () => root.hasAttribute('data-e-report-selection');

    function reportSelection(keys) {
        return sendAction(form, { 'e.action': 'select', 'e.selected': [], 'e.keys': JSON.stringify(keys) }, { optimistic: true });
    }

    const checkedKeys = () => selectionInputs().filter(input => input.checked).map(input => input.value);

    function changeLoadedSelection(shownBefore) {
        showSelection();
        if (!reportsSelection()) {
            return;
        }
        confirmed ??= new Set(shownBefore);
        queueSelection(async superseded => {
            const keys = checkedKeys();
            const result = await reportSelection(keys);
            if (result.ok) {
                confirmed = new Set(keys);
            } else if (!superseded() && confirmed) {
                for (const input of selectionInputs()) {
                    input.checked = confirmed.has(input.value);
                }
                showSelection();
            }
        });
    }

    // Every row of a paged grid, or of those its filters leave, without putting them on the page.
    async function readAllRows(url) {
        const incoming = await readRegion(root, url, { headers: { 'Emblazor-All-Rows': root.dataset.eId } });
        if (!incoming) {
            return null;
        }
        if (incoming.hasAttribute('data-e-too-many')) {
            showToast({ message: incoming.dataset.eTooMany, level: 'warning' });
            return null;
        }
        return rowsIn(incoming.querySelector('[data-e-body]'));
    }

    // Shows what was chosen on the rows now on the page, and takes note of rows seen for the first time.
    function showChosen() {
        for (const input of selectionInputs()) {
            if (chosen.has(input.value)) {
                input.checked = chosen.get(input.value);
            } else {
                input.checked &&= !(single() && picked);
                chosen.set(input.value, input.checked);
            }
        }
        showSelection();
    }

    // The handler is given every selected key, including ones preselected on pages nobody has opened.
    async function seedSelection(shownBefore) {
        if (seeded || single() || !reportsSelection()) {
            return true;
        }
        const url = new URL(location.href);
        for (const name of [...url.searchParams.keys()]) {
            if (name.startsWith(`${prefix}q.`)) {
                url.searchParams.delete(name);
            }
        }
        const rows = await readAllRows(url);
        if (!rows) {
            return false;
        }
        for (const row of rows) {
            chosen.set(row.dataset.eKey, row.hasAttribute('data-selected'));
        }
        for (const [key, selected] of shownBefore) {
            chosen.set(key, selected);
        }
        seeded = true;
        return true;
    }

    async function changePagedSelection(changed, all, shownBefore, change) {
        const before = new Map([...chosen, ...shownBefore]);
        const rows = await seedSelection(shownBefore) && (all === null || await readAllRows(new URL(location.href)));
        if (!rows) {
            chosen.clear();
            before.forEach((selected, key) => chosen.set(key, selected));
            showChosen();
            return;
        }
        if (all !== null) {
            for (const row of rows) {
                chosen.set(row.dataset.eKey, all);
            }
        } else if (single()) {
            picked = true;
            for (const key of chosen.keys()) {
                chosen.set(key, false);
            }
        }
        for (const [key, selected] of changed) {
            chosen.set(key, selected);
        }
        showChosen();
        if (!reportsSelection()) {
            return;
        }
        confirmed ??= before;
        const sent = new Map(chosen);
        const result = await reportSelection([...sent].filter(([, selected]) => selected).map(([key]) => key));
        if (result.ok) {
            confirmed = sent;
        } else if (change === changes) {
            // What the server last accepted, whatever was chosen and refused or lost in between.
            const restored = new Map([...before, ...confirmed]);
            chosen.clear();
            restored.forEach((selected, key) => chosen.set(key, selected));
            showChosen();
        }
    }

    function onSelectionChange(event) {
        const isAll = event.target.matches('[data-e-select-all]');
        if (!isAll && !event.target.matches('[data-e-select]')) {
            return;
        }
        // Rows still carry the selection as last shown, which is what a failed report restores.
        const inputs = selectionInputs();
        const shown = inputs.filter(input => input.closest('tr').hasAttribute('data-selected'));
        if (isAll) {
            for (const input of inputs) {
                if (!input.closest('tr').hidden) {
                    input.checked = event.target.checked;
                }
            }
        }
        if (clientMode) {
            changeLoadedSelection(shown.map(input => input.value));
            return;
        }
        const shownBefore = new Map(inputs.map(input => [input.value, shown.includes(input)]));
        const changed = new Map((isAll ? inputs : [event.target]).map(input => [input.value, input.checked]));
        const all = isAll ? event.target.checked : null;
        showSelection();
        // One at a time, so that a slow answer can't undo a later choice.
        const change = ++changes;
        choosing = choosing.then(() => changePagedSelection(changed, all, shownBefore, change));
    }

    // ── Row actions ──

    async function onRowAction(event) {
        const button = event.target.closest('[data-e-row-action]');
        if (!button || !body.contains(button)) {
            return;
        }
        event.preventDefault();
        const row = button.closest('tr');
        if (running.has(row)) {
            return;
        }
        running.add(row);
        try {
            await runRowAction(row, button);
        } finally {
            running.delete(row);
        }
    }

    async function runRowAction(row, button) {
        if (button.dataset.eConfirm && !(await confirmAction({ message: button.dataset.eConfirm, danger: button.dataset.variant === 'danger' }))) {
            return;
        }
        const result = await pending(row, sendAction(form, {
            'e.action': 'row',
            'e.name': button.dataset.eRowAction,
            'e.key': row.dataset.eKey,
            'e.ticket': button.dataset.eTicket,
        }));
        if (!result.ok) {
            return;
        }
        if (result.data?.remove) {
            removeRow(row, button.dataset.eRowAction);
        } else if (result.region) {
            swapRow(row, result.region);
        }
    }

    // The same action on the next row, so that several rows can be worked through from the keyboard.
    function focusAfterRemoval(row, action) {
        const rows = dataRows().filter(r => !r.hidden && r !== row);
        const next = rows.find(r => row.compareDocumentPosition(r) & Node.DOCUMENT_POSITION_FOLLOWING) ?? rows.at(-1);
        const wrapper = root.querySelector('[data-e-table-wrapper]');
        if (!next) {
            wrapper.tabIndex = -1;
            return wrapper;
        }
        return next.querySelector(`[data-e-row-action="${CSS.escape(action)}"]:not(:disabled)`) ?? stops(next)[0] ?? wrapper;
    }

    function removeRow(row, action) {
        const hadFocus = row.contains(document.activeElement) || document.activeElement === document.body;
        const target = hadFocus ? focusAfterRemoval(row, action) : null;
        row.remove();
        announce(strings().rowRemoved);
        chosen.delete(row.dataset.eKey);
        if (target && isGrid() && target.matches('td, [data-e-select], [data-e-row-action]')) {
            setTabStop(target);
        }
        target?.focus();
        ensureTabStop();

        // Only the server knows which row moves onto this page, and what the totals are now.
        if (!clientMode) {
            query(new URL(location.href));
            return;
        }
        const rows = dataRows();
        if (rows.length === 0) {
            showEmptyRow();
        }
        updateSummary(rows.filter(r => !r.hidden).length, rows.length);
        showSelection();
    }

    function showEmptyRow() {
        const empty = root.querySelector('template[data-e-empty-row]')?.content.firstElementChild.cloneNode(true);
        if (!empty) {
            return;
        }
        empty.firstElementChild.colSpan = visibleColumnCount();
        body.replaceChildren(empty);
        globalThis.__emblazor?.scan(empty);
    }

    // ── Column layout ──

    const LAYOUT_VERSION = 1;

    // What the server rendered, which is what resetting the layout goes back to.
    const defaults = headers().map(th => ({ col: th.dataset.eCol, visible: !th.hidden, width: th.style.width }));

    function storedLayout() {
        try {
            const layout = JSON.parse(localStorage.getItem(storageKey));
            return layout?.version === LAYOUT_VERSION ? layout : {};
        } catch {
            return {};
        }
    }

    // A layout saved while a feature was on must not apply once nobody can undo it.
    function loadLayout() {
        const { order, visible, widths } = storedLayout();
        const layout = {};
        if (reorderable() && Array.isArray(order)) {
            layout.order = order;
        }
        if (root.querySelector('[data-e-columns-button]') && visible) {
            layout.visible = visible;
        }
        if (root.hasAttribute('data-e-resizable') && widths) {
            layout.widths = widths;
        }
        return layout;
    }

    function saveLayout(change) {
        try {
            localStorage.setItem(storageKey, JSON.stringify({ ...storedLayout(), ...change, version: LAYOUT_VERSION }));
        } catch {
            // Storage can be full or disabled; the layout then simply isn't remembered.
        }
        showResetButton();
    }

    function showResetButton() {
        const button = root.querySelector('[data-e-reset-layout]');
        if (button) {
            button.hidden = Object.keys(loadLayout()).length === 0;
        }
    }

    function resetLayout() {
        try {
            localStorage.removeItem(storageKey);
        } catch {
            // Nothing could have been saved either.
        }
        for (const row of table.rows) {
            arrange(row, defaults.map(column => column.col));
        }
        for (const { col, visible, width } of defaults) {
            setColumnVisible(col, visible);
            const th = header(col);
            if (th) {
                th.style.width = width;
                showWidth(th);
            }
        }
        showResetButton();
        (root.querySelector('[data-e-columns-button]') ?? root.querySelector('[data-e-table-wrapper]')).focus();
    }

    function visibleColumnCount() {
        return table.tHead.rows[0].querySelectorAll(':scope > th:not([hidden])').length;
    }

    function setColumnVisible(col, visible) {
        for (const cell of table.querySelectorAll(`[data-e-col="${CSS.escape(col)}"]`)) {
            cell.hidden = !visible;
        }
        const toggle = root.querySelector(`[data-e-column-toggle="${CSS.escape(col)}"]`);
        if (toggle) {
            toggle.checked = visible;
        }
        for (const cell of body.querySelectorAll('[data-e-empty] > td, [data-e-no-matches] > td')) {
            cell.colSpan = visibleColumnCount();
        }
        keepOneColumn();
        ensureTabStop();
    }

    // The last column standing can't be hidden.
    function keepOneColumn() {
        const shown = headers().filter(th => !th.hidden);
        for (const toggle of root.querySelectorAll('[data-e-column-toggle]')) {
            toggle.disabled = shown.length === 1 && shown[0].dataset.eCol === toggle.dataset.eColumnToggle;
        }
    }

    function moveColumn(col, before) {
        const order = headers().map(th => th.dataset.eCol).filter(other => other !== col);
        const at = before ? order.indexOf(before) : -1;
        order.splice(at < 0 ? order.length : at, 0, col);
        for (const row of table.rows) {
            arrange(row, order);
        }
    }

    function applyLayout() {
        const layout = loadLayout();
        if (layout.order) {
            const known = headers().map(th => th.dataset.eCol);
            const saved = layout.order.filter(col => known.includes(col));
            const order = [...saved, ...known.filter(col => !saved.includes(col))];
            for (const row of table.rows) {
                arrange(row, order);
            }
        }
        const visible = layout.visible ?? {};
        if (headers().some(th => visible[th.dataset.eCol] ?? !th.hidden)) {
            for (const [col, shown] of Object.entries(visible)) {
                if (header(col)) {
                    setColumnVisible(col, shown);
                }
            }
        }
        for (const [col, width] of Object.entries(layout.widths ?? {})) {
            const th = header(col);
            if (th && typeof width === 'number') {
                th.style.width = `${width}px`;
                showWidth(th);
            }
        }
        keepOneColumn();
        showResetButton();
    }

    function onColumnToggle(event) {
        const toggle = event.target.closest('[data-e-column-toggle]');
        if (!toggle) {
            return;
        }
        setColumnVisible(toggle.dataset.eColumnToggle, toggle.checked);
        const visible = storedLayout().visible ?? {};
        visible[toggle.dataset.eColumnToggle] = toggle.checked;
        saveLayout({ visible });
    }

    const MIN_WIDTH = 40;

    function showWidth(th) {
        const handle = th.querySelector('[data-e-resize]');
        if (handle && !th.hidden) {
            handle.setAttribute('aria-valuemin', String(MIN_WIDTH));
            handle.setAttribute('aria-valuenow', String(Math.round(th.getBoundingClientRect().width)));
        }
    }

    function setWidth(th, width) {
        th.style.width = `${Math.max(MIN_WIDTH, Math.round(width))}px`;
        showWidth(th);
    }

    function saveWidth(th) {
        const widths = storedLayout().widths ?? {};
        widths[th.dataset.eCol] = Math.round(th.getBoundingClientRect().width);
        saveLayout({ widths });
    }

    function resetWidth(th) {
        th.style.width = '';
        showWidth(th);
        const widths = storedLayout().widths ?? {};
        delete widths[th.dataset.eCol];
        saveLayout({ widths });
    }

    const directionOf = element => (getComputedStyle(element).direction === 'rtl' ? -1 : 1);

    function onResizeKeyDown(event) {
        const handle = event.target.closest('[data-e-resize]');
        if (!handle) {
            return;
        }
        const th = handle.closest('th');
        if (event.key === 'Home') {
            event.preventDefault();
            resetWidth(th);
        } else if (event.key === 'ArrowLeft' || event.key === 'ArrowRight') {
            event.preventDefault();
            const step = (event.shiftKey ? 50 : 10) * (event.key === 'ArrowRight' ? 1 : -1) * directionOf(th);
            setWidth(th, th.getBoundingClientRect().width + step);
            saveWidth(th);
        }
    }

    function onReorderKeyDown(event) {
        const th = event.target.closest('th[data-e-col]');
        if (!th || !reorderable() || !event.altKey || !event.shiftKey || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) {
            return;
        }
        event.preventDefault();
        const forward = (event.key === 'ArrowRight' ? 1 : -1) * directionOf(th) > 0;
        const shown = headers().filter(other => !other.hidden);
        const neighbor = shown[shown.indexOf(th) + (forward ? 1 : -1)];
        if (!neighbor) {
            return;
        }
        const focused = event.target;
        const order = headers().map(other => other.dataset.eCol);
        const before = forward ? order[order.indexOf(neighbor.dataset.eCol) + 1] ?? null : neighbor.dataset.eCol;
        moveColumn(th.dataset.eCol, before);
        focused.focus();
        saveLayout({ order: headers().map(other => other.dataset.eCol) });
    }

    function onResizeStart(event) {
        const handle = event.target.closest('[data-e-resize]');
        if (!handle || event.button !== 0) {
            return;
        }
        event.preventDefault();
        const th = handle.closest('th');
        const startX = event.clientX;
        const startWidth = th.getBoundingClientRect().width;
        const direction = directionOf(th);
        handle.setPointerCapture(event.pointerId);
        root.dataset.state = 'resizing';
        const move = e => setWidth(th, startWidth + (e.clientX - startX) * direction);
        const end = () => {
            handle.removeEventListener('pointermove', move);
            handle.removeEventListener('pointerup', end);
            handle.removeEventListener('pointercancel', end);
            delete root.dataset.state;
            saveWidth(th);
        };
        handle.addEventListener('pointermove', move);
        handle.addEventListener('pointerup', end);
        handle.addEventListener('pointercancel', end);
    }

    function onResizeReset(event) {
        const handle = event.target.closest('[data-e-resize]');
        if (handle) {
            resetWidth(handle.closest('th'));
        }
    }

    let dragged = null;

    function onDragStart(event) {
        const th = event.target.closest?.('th[data-e-col][draggable="true"]');
        if (!th || event.target.closest('[data-e-resize]')) {
            return;
        }
        dragged = th.dataset.eCol;
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', dragged);
        th.dataset.state = 'dragging';
    }

    function onDragOver(event) {
        const th = event.target.closest?.('th[data-e-col]');
        if (dragged && th && th.dataset.eCol !== dragged) {
            event.preventDefault();
            event.dataTransfer.dropEffect = 'move';
        }
    }

    function onDrop(event) {
        const th = event.target.closest?.('th[data-e-col]');
        if (!dragged || !th || th.dataset.eCol === dragged) {
            return;
        }
        event.preventDefault();
        const rect = th.getBoundingClientRect();
        const after = (event.clientX - rect.left - rect.width / 2) * directionOf(th) > 0;
        const before = after ? th.nextElementSibling?.dataset.eCol ?? null : th.dataset.eCol;
        moveColumn(dragged, before);
        saveLayout({ order: headers().map(h => h.dataset.eCol) });
    }

    function onDragEnd() {
        const th = dragged && header(dragged);
        if (th) {
            delete th.dataset.state;
        }
        dragged = null;
    }

    // ── CSV export ──

    function csvField(value) {
        let text = String(value ?? '');
        if (/^[=+\-@\t\r]/.test(text) && !/^-?\d+(\.\d+)?$/.test(text)) {
            text = `'${text}`;
        }
        return /[",\r\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
    }

    async function exportCsv() {
        const rows = clientMode ? dataRows().filter(r => !r.hidden) : await readAllRows(new URL(location.href));
        if (!rows) {
            return;
        }
        const columns = headers().filter(th => !th.hidden);
        const lines = [columns.map(th => csvField(th.dataset.eLabel ?? th.textContent.trim())).join(',')];
        for (const row of rows) {
            lines.push(columns.map(th => {
                const cell = cellOf(row, th.dataset.eCol);
                return csvField(cell?.dataset.eValue ?? cell?.dataset.eText ?? cell?.textContent.trim());
            }).join(','));
        }
        const blob = new Blob(['﻿', lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
        const link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        link.download = `${root.dataset.eExportName || 'grid'}.csv`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    }

    // ── Wiring ──

    function on(target, type, handler, options) {
        target.addEventListener(type, handler, options);
        cleanups.push(() => target.removeEventListener(type, handler, options));
    }

    on(root, 'click', event => {
        if (event.target.closest('[data-e-export]')) {
            exportCsv();
            return;
        }
        if (event.target.closest('[data-e-reset-layout]')) {
            resetLayout();
            return;
        }
        onSortClick(event);
        if (!event.defaultPrevented) {
            onPageClick(event);
        }
        if (!event.defaultPrevented) {
            onRowAction(event);
        }
    });
    on(root, 'input', onFilterInput);
    on(root, 'compositionend', onFilterInput);
    on(root, 'change', event => {
        onColumnToggle(event);
        onSelectionChange(event);
        onEditorChange(event);
    });
    on(root, 'submit', onFilterSubmit);
    on(root, 'pointerdown', event => {
        if (editing && event.target === editing.editor) {
            editing.byKeyboard = false;
        }
    });
    on(root, 'keydown', event => {
        if (composing(event)) {
            return;
        }
        onEditorKeyDown(event);
        onResizeKeyDown(event);
        onReorderKeyDown(event);
        if (!event.defaultPrevented) {
            onGridKeyDown(event);
        }
    });
    on(root, 'focusout', onFocusOut);
    on(root, 'focusin', onStopFocus);
    on(root, 'pointerdown', onResizeStart);
    on(root, 'dblclick', event => {
        onResizeReset(event);
        onCellDoubleClick(event);
    });
    on(root, 'dragstart', onDragStart);
    on(root, 'dragover', onDragOver);
    on(root, 'drop', onDrop);
    on(root, 'dragend', onDragEnd);

    const picker = root.querySelector('[data-e-columns-button]');
    const pickerPopover = picker && document.getElementById(picker.getAttribute('popovertarget'));
    if (pickerPopover) {
        cleanups.push(follow(pickerPopover, picker, { placement: 'bottom-end' }));
    }

    function refresh() {
        revealScriptedControls();
        applyLayout();
        if (clientMode) {
            confirmed = null;
            showSelection();
        } else {
            showChosen();
        }
        if (clientMode && filterInputs().some(input => input.value.trim())) {
            applyFilters();
        }
    }

    refresh();

    return {
        update: refresh,
        dispose() {
            queryFilters.cancel();
            querying?.abort();
            for (const cleanup of cleanups) {
                cleanup();
            }
        },
    };
}
