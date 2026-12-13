import { actionForm, fetchRegions, pending, sendAction } from '../core/action.js';
import { confirmAction } from '../core/confirm.js';
import { debounce, setFlag, strings } from '../core/dom.js';
import { morph, parseElement } from '../core/morph.js';
import { follow } from '../core/popover.js';

const collator = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' });

/**
 * KGrid: client-side sort and filter for loaded rows, server queries that swap in just the grid for paged grids
 * (URL kept in sync either way), inline editing, selection, row actions, column layout (remembered in
 * localStorage) and CSV export.
 */
export function init(root) {
    const form = actionForm(root);
    const table = root.querySelector('[data-k-table]');
    const body = root.querySelector('[data-k-body]');
    const clientMode = root.dataset.kMode === 'client';
    const prefix = root.dataset.kQueryPrefix ?? '';
    const storageKey = `kindling:grid:${location.pathname}:${root.dataset.kId}`;
    const cleanups = [];
    let editing = null;
    let querying = null;
    let shownUrl = location.href;

    const headers = () => [...table.tHead.rows[0].querySelectorAll('th[data-k-col]')];
    const header = col => table.tHead.rows[0].querySelector(`th[data-k-col="${CSS.escape(col)}"]`);
    const dataRows = () => [...body.rows].filter(row => row.hasAttribute('data-k-key'));
    const cellOf = (row, col) => row.querySelector(`:scope > td[data-k-col="${CSS.escape(col)}"]`);
    const filterInputs = () => [...root.querySelectorAll('[data-k-filter]')];

    function revealScriptedControls() {
        for (const element of root.querySelectorAll('[data-k-columns-button], [data-k-export], [data-k-select-all], [data-k-resize]')) {
            element.hidden = false;
        }
        for (const th of headers()) {
            th.draggable = root.hasAttribute('data-k-reorderable');
        }
        const first = body.querySelector('td[data-k-col]:not([hidden])');
        if (table.getAttribute('role') === 'grid' && first && !body.querySelector('td[tabindex="0"]')) {
            first.tabIndex = 0;
        }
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
        const result = await fetchRegions([root], url, { signal: controller.signal });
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
        return cell.dataset.kSort ?? cell.dataset.kText ?? cell.textContent.trim();
    }

    function comparer(type) {
        if (type === 'number') {
            const number = value => (value === '' ? -Infinity : Number.parseFloat(value));
            return (a, b) => number(a) - number(b);
        }
        if (type === 'date') {
            return (a, b) => (a < b ? -1 : a > b ? 1 : 0);
        }
        return (a, b) => collator.compare(a, b);
    }

    function sortRows(col, descending) {
        const compare = comparer(header(col)?.dataset.kSortType);
        const direction = descending ? -1 : 1;
        const rows = dataRows().map(row => ({ row, value: sortValue(row, col) }));
        rows.sort((a, b) => direction * compare(a.value, b.value));
        const anchorRow = body.querySelector('[data-k-no-matches]');
        for (const { row } of rows) {
            body.insertBefore(row, anchorRow);
        }
    }

    function showSort(col, descending) {
        for (const th of headers()) {
            const link = th.querySelector('[data-k-sort-link]');
            if (!link) {
                continue;
            }
            const active = th.dataset.kCol === col;
            if (active) {
                th.setAttribute('aria-sort', descending ? 'descending' : 'ascending');
            } else {
                th.removeAttribute('aria-sort');
            }
            const icon = link.querySelector('[data-k-sort-icon]');
            if (icon) {
                icon.textContent = active ? (descending ? '↓' : '↑') : '↕';
            }
            const next = active && !descending ? `-${th.dataset.kCol}` : th.dataset.kCol;
            link.href = urlWith({ [`${prefix}sort`]: next, [`${prefix}page`]: null }).href;
        }
    }

    function onSortClick(event) {
        const link = event.target.closest('[data-k-sort-link]');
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
        sortRows(th.dataset.kCol, descending);
        showSort(th.dataset.kCol, descending);
        replaceUrl(urlWith({ [`${prefix}sort`]: descending ? `-${th.dataset.kCol}` : th.dataset.kCol }));
    }

    // ── Filtering ──

    function cellText(row, col) {
        const cell = cellOf(row, col);
        return (cell?.dataset.kText ?? cell?.textContent ?? '').trim().toLocaleLowerCase();
    }

    function applyFilters() {
        const terms = filterInputs()
            .map(input => ({ col: input.dataset.kFilter, term: input.value.trim().toLocaleLowerCase() }))
            .filter(f => f.term);
        let shown = 0;
        const rows = dataRows();
        for (const row of rows) {
            const visible = terms.every(f => cellText(row, f.col).includes(f.term));
            row.hidden = !visible;
            shown += visible ? 1 : 0;
        }
        const noMatches = body.querySelector('[data-k-no-matches]');
        if (noMatches) {
            noMatches.hidden = shown > 0 || rows.length === 0;
        }
        updateSummary(shown, rows.length);
    }

    function updateSummary(shown, total) {
        const summary = root.querySelector('[data-k-summary]');
        if (!summary?.dataset.kFormat) {
            return;
        }
        const format = shown === total ? summary.dataset.kFormatAll : summary.dataset.kFormat;
        const values = shown === total ? [total] : [shown, total];
        summary.textContent = format.replace(/\{(\d)\}/g, (_, index) => String(values[Number(index)]));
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
        const input = event.target.closest('[data-k-filter]');
        if (!input) {
            return;
        }
        if (clientMode) {
            applyFilters();
            replaceUrl(filterUrl());
            return;
        }
        queryFilters();
    }

    function onFilterSubmit(event) {
        if (!event.target.matches('[data-k-filter-form]')) {
            return;
        }
        event.preventDefault();
        if (!clientMode) {
            queryFilters.cancel();
            query(filterUrl());
        }
    }

    function onPageClick(event) {
        const link = event.target.closest('[data-k-footer] a[href]');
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
        if (editor.dataset.kFormat && value !== '') {
            const { locale, ...options } = JSON.parse(editor.dataset.kFormat);
            return new Intl.NumberFormat(locale, options).format(Number(value));
        }
        return value;
    }

    function sortValueFor(editor, value) {
        if (editor.type === 'checkbox') {
            return value === 'true' ? '1' : '0';
        }
        if (editor instanceof HTMLSelectElement) {
            return editor.selectedOptions[0]?.dataset.kSort ?? value;
        }
        return value;
    }

    function startEdit(cell, { initial, value, errors } = {}) {
        if (editing || cell.dataset.state === 'pending') {
            return;
        }
        const col = cell.dataset.kCol;
        const editor = root.querySelector(`template[data-k-editor="${CSS.escape(col)}"]`)?.content.firstElementChild.cloneNode(true);
        if (!editor) {
            return;
        }
        const oldValue = cell.dataset.kValue ?? '';
        const current = value ?? oldValue;
        if (editor.type === 'checkbox') {
            editor.checked = current === 'true';
        } else {
            editor.value = initial ?? current;
        }

        editing = { cell, row: cell.closest('tr'), col, editor, oldValue, original: [...cell.childNodes] };
        cell.dataset.state = 'editing';
        cell.replaceChildren(editor);
        editor.focus();
        if (initial === undefined && editor.select && editor.type !== 'checkbox') {
            editor.select();
        }
        if (errors?.length) {
            showEditorError(errors.join(' '));
        }
    }

    function showEditorError(message) {
        const { cell, editor } = editing;
        let slot = cell.querySelector('[data-k-editor-message]');
        if (!slot) {
            slot = root.querySelector('template[data-k-editor-error]')?.content.firstElementChild.cloneNode(true);
            if (!slot) {
                return;
            }
            slot.id = `${root.dataset.kId}-edit-error`;
            cell.append(slot);
        }
        slot.textContent = message;
        editor.setAttribute('aria-invalid', 'true');
        editor.setAttribute('aria-describedby', slot.id);
        setFlag(cell, 'data-invalid', true);
    }

    function endEdit(state, nodes) {
        state.cell.replaceChildren(...nodes);
        delete state.cell.dataset.state;
        setFlag(state.cell, 'data-invalid', false);
    }

    function cancelEdit() {
        const state = editing;
        editing = null;
        endEdit(state, state.original);
        state.cell.focus();
    }

    async function commitEdit(next) {
        const state = editing;
        if (!state) {
            return;
        }
        const { cell, row, col, editor } = state;
        if (!editor.checkValidity()) {
            showEditorError(editor.validationMessage);
            return;
        }
        const value = readEditor(editor);
        editing = null;
        if (value === state.oldValue) {
            endEdit(state, state.original);
            (next ?? cell).focus();
            return;
        }

        const templated = cell.hasAttribute('data-k-template');
        const oldSort = cell.dataset.kSort;
        endEdit(state, templated ? state.original : [document.createTextNode(displayFor(editor, value))]);
        cell.dataset.kValue = value;
        if (oldSort !== undefined) {
            cell.dataset.kSort = sortValueFor(editor, value);
        }
        cell.dataset.state = 'pending';
        (next ?? cell).focus();

        // A templated cell's new look comes from the server, so it can't be shown without one.
        const result = await pending(cell, sendAction(form, {
            'k.action': 'update',
            'k.key': row.dataset.kKey,
            [`v.${col}`]: value,
        }, { optimistic: !templated }));
        delete cell.dataset.state;

        if (result.ok) {
            const changed = result.data?.cells ?? {};
            for (const [field, update] of Object.entries(changed)) {
                const target = cellOf(row, field);
                if (!target) {
                    continue;
                }
                if (!target.hasAttribute('data-k-template')) {
                    target.textContent = update.display;
                }
                target.dataset.kValue = update.value ?? '';
                if (target.hasAttribute('data-k-sort') && update.sort !== null && update.sort !== undefined) {
                    target.dataset.kSort = update.sort;
                }
            }
            if (result.region) {
                morph(row, parseElement(result.region));
            }
            cell.dataset.state = 'saved';
            setTimeout(() => cell.dataset.state === 'saved' && delete cell.dataset.state, 1500);
            return;
        }

        endEdit(state, state.original);
        cell.dataset.kValue = state.oldValue;
        if (oldSort !== undefined) {
            cell.dataset.kSort = oldSort;
        }
        if (result.errors) {
            const messages = result.errors[col] ?? result.errors[''] ?? Object.values(result.errors).flat();
            startEdit(cell, { value, errors: messages });
        }
    }

    function editableCells() {
        return [...body.querySelectorAll('tr:not([hidden]) > td[data-k-editable]:not([hidden])')];
    }

    function onEditorKeyDown(event) {
        if (!editing || !editing.cell.contains(event.target)) {
            return;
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
        if (editing && event.target === editing.editor && (editing.editor.type === 'checkbox' || editing.editor instanceof HTMLSelectElement)) {
            commitEdit();
        }
    }

    function onFocusOut(event) {
        if (editing && event.target === editing.editor && !editing.cell.contains(event.relatedTarget)) {
            commitEdit(event.relatedTarget?.closest?.('td') ? event.relatedTarget : null);
        }
    }

    function onCellClick(event) {
        const cell = event.target.closest('td[data-k-editable]');
        if (!cell || !body.contains(cell) || cell.dataset.state === 'editing' || event.target.closest('a, button, input, select, textarea')) {
            return;
        }
        startEdit(cell);
    }

    // ── Keyboard navigation (role="grid") ──

    function moveFocus(from, to) {
        if (!to) {
            return;
        }
        from.tabIndex = -1;
        to.tabIndex = 0;
        to.focus();
    }

    function onGridKeyDown(event) {
        const cell = event.target;
        if (editing || !(cell instanceof HTMLTableCellElement) || !body.contains(cell) || !cell.hasAttribute('data-k-col')) {
            return;
        }
        const row = cell.parentElement;
        const cells = [...row.querySelectorAll(':scope > td[data-k-col]:not([hidden])')];
        const rows = dataRows().filter(r => !r.hidden);
        const sameColumn = r => r && cellOf(r, cell.dataset.kCol);
        const index = cells.indexOf(cell);
        const rowIndex = rows.indexOf(row);
        let target = null;
        switch (event.key) {
            case 'ArrowRight': target = cells[index + 1]; break;
            case 'ArrowLeft': target = cells[index - 1]; break;
            case 'ArrowDown': target = sameColumn(rows[rowIndex + 1]); break;
            case 'ArrowUp': target = sameColumn(rows[rowIndex - 1]); break;
            case 'Home': target = event.ctrlKey ? rows[0]?.querySelector('td[data-k-col]:not([hidden])') : cells[0]; break;
            case 'End': target = event.ctrlKey ? [...(rows.at(-1)?.querySelectorAll('td[data-k-col]:not([hidden])') ?? [])].at(-1) : cells.at(-1); break;
            case 'Enter':
            case 'F2':
                if (cell.hasAttribute('data-k-editable')) {
                    event.preventDefault();
                    startEdit(cell);
                }
                return;
            default:
                if (cell.hasAttribute('data-k-editable') && event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
                    const editor = root.querySelector(`template[data-k-editor="${CSS.escape(cell.dataset.kCol)}"]`)?.content.firstElementChild;
                    if (editor && !(editor instanceof HTMLSelectElement) && editor.type !== 'checkbox') {
                        event.preventDefault();
                        startEdit(cell, { initial: event.key });
                    }
                }
                return;
        }
        if (target) {
            event.preventDefault();
            moveFocus(cell, target);
        }
    }

    function onCellFocus(event) {
        const cell = event.target;
        if (table.getAttribute('role') !== 'grid' || !(cell instanceof HTMLTableCellElement) || !body.contains(cell)) {
            return;
        }
        for (const other of body.querySelectorAll('td[tabindex="0"]')) {
            if (other !== cell) {
                other.tabIndex = -1;
            }
        }
        cell.tabIndex = 0;
    }

    // ── Selection ──

    function selectionInputs() {
        return [...body.querySelectorAll('[data-k-select]')];
    }

    function showSelection() {
        const inputs = selectionInputs();
        for (const input of inputs) {
            const row = input.closest('tr');
            setFlag(row, 'data-selected', input.checked);
            row.setAttribute('aria-selected', String(input.checked));
        }
        const all = root.querySelector('[data-k-select-all]');
        if (all) {
            const visible = inputs.filter(input => !input.closest('tr').hidden);
            const checked = visible.filter(input => input.checked).length;
            all.checked = visible.length > 0 && checked === visible.length;
            all.indeterminate = checked > 0 && checked < visible.length;
        }
    }

    async function reportSelection(previous) {
        showSelection();
        if (!root.hasAttribute('data-k-report-selection')) {
            return;
        }
        const result = await sendAction(form, { 'k.action': 'select' }, { optimistic: true });
        if (!result.ok) {
            for (const input of selectionInputs()) {
                input.checked = previous.has(input);
            }
            showSelection();
        }
    }

    function onSelectionChange(event) {
        const isAll = event.target.matches('[data-k-select-all]');
        if (!isAll && !event.target.matches('[data-k-select]')) {
            return;
        }
        // Rows still carry the selection as last shown, which is what a failed report restores.
        const previous = new Set(selectionInputs().filter(input => input.closest('tr').hasAttribute('data-selected')));
        if (isAll) {
            for (const input of selectionInputs()) {
                if (!input.closest('tr').hidden) {
                    input.checked = event.target.checked;
                }
            }
        }
        reportSelection(previous);
    }

    // ── Row actions ──

    async function onRowAction(event) {
        const button = event.target.closest('[data-k-row-action]');
        if (!button || !body.contains(button)) {
            return;
        }
        event.preventDefault();
        if (button.dataset.kConfirm && !(await confirmAction({ message: button.dataset.kConfirm, danger: button.dataset.variant === 'danger' }))) {
            return;
        }
        const row = button.closest('tr');
        const result = await pending(row, sendAction(form, {
            'k.action': 'row',
            'k.name': button.dataset.kRowAction,
            'k.key': row.dataset.kKey,
        }));
        if (!result.ok) {
            return;
        }
        if (result.data?.remove) {
            removeRow(row);
        } else if (result.region) {
            morph(row, parseElement(result.region));
        }
    }

    function removeRow(row) {
        const focusTarget = row.nextElementSibling?.querySelector('[data-k-row-action], td[data-k-col]') ?? row.previousElementSibling?.querySelector('[data-k-row-action], td[data-k-col]');
        row.remove();
        focusTarget?.focus();
        const rows = dataRows();
        const shown = rows.filter(r => !r.hidden).length;
        if (clientMode) {
            updateSummary(shown, rows.length);
        }
        showSelection();
    }

    // ── Column layout ──

    function loadLayout() {
        try {
            return JSON.parse(localStorage.getItem(storageKey)) ?? {};
        } catch {
            return {};
        }
    }

    function saveLayout(change) {
        try {
            localStorage.setItem(storageKey, JSON.stringify({ ...loadLayout(), ...change }));
        } catch {
            // Storage can be full or disabled; the layout then simply isn't remembered.
        }
    }

    function visibleColumnCount() {
        return table.tHead.rows[0].querySelectorAll(':scope > th:not([hidden])').length;
    }

    function setColumnVisible(col, visible) {
        for (const cell of table.querySelectorAll(`[data-k-col="${CSS.escape(col)}"]`)) {
            cell.hidden = !visible;
        }
        const toggle = root.querySelector(`[data-k-column-toggle="${CSS.escape(col)}"]`);
        if (toggle) {
            toggle.checked = visible;
        }
        for (const cell of body.querySelectorAll('[data-k-empty] > td, [data-k-no-matches] > td')) {
            cell.colSpan = visibleColumnCount();
        }
    }

    function moveColumn(col, before) {
        for (const row of table.rows) {
            const cell = row.querySelector(`:scope > [data-k-col="${CSS.escape(col)}"]`);
            if (!cell) {
                continue;
            }
            const anchorCell = before ? row.querySelector(`:scope > [data-k-col="${CSS.escape(before)}"]`) : row.querySelector(':scope > [data-k-actions-col]');
            row.insertBefore(cell, anchorCell ?? null);
        }
    }

    function applyLayout() {
        const layout = loadLayout();
        if (Array.isArray(layout.order)) {
            const known = new Set(headers().map(th => th.dataset.kCol));
            const order = layout.order.filter(col => known.has(col));
            for (const col of order) {
                moveColumn(col, null);
            }
        }
        for (const [col, visible] of Object.entries(layout.visible ?? {})) {
            if (header(col)) {
                setColumnVisible(col, visible);
            }
        }
        for (const [col, width] of Object.entries(layout.widths ?? {})) {
            const th = header(col);
            if (th && typeof width === 'number') {
                th.style.width = `${width}px`;
            }
        }
    }

    function onColumnToggle(event) {
        const toggle = event.target.closest('[data-k-column-toggle]');
        if (!toggle) {
            return;
        }
        setColumnVisible(toggle.dataset.kColumnToggle, toggle.checked);
        const visible = loadLayout().visible ?? {};
        visible[toggle.dataset.kColumnToggle] = toggle.checked;
        saveLayout({ visible });
    }

    function onResizeStart(event) {
        const handle = event.target.closest('[data-k-resize]');
        if (!handle || event.button !== 0) {
            return;
        }
        event.preventDefault();
        const th = handle.closest('th');
        const startX = event.clientX;
        const startWidth = th.getBoundingClientRect().width;
        const rtl = getComputedStyle(th).direction === 'rtl';
        handle.setPointerCapture(event.pointerId);
        root.dataset.state = 'resizing';
        const move = e => {
            const delta = (e.clientX - startX) * (rtl ? -1 : 1);
            th.style.width = `${Math.max(40, Math.round(startWidth + delta))}px`;
        };
        const end = () => {
            handle.removeEventListener('pointermove', move);
            handle.removeEventListener('pointerup', end);
            handle.removeEventListener('pointercancel', end);
            delete root.dataset.state;
            const widths = loadLayout().widths ?? {};
            widths[th.dataset.kCol] = Math.round(th.getBoundingClientRect().width);
            saveLayout({ widths });
        };
        handle.addEventListener('pointermove', move);
        handle.addEventListener('pointerup', end);
        handle.addEventListener('pointercancel', end);
    }

    function onResizeReset(event) {
        const handle = event.target.closest('[data-k-resize]');
        if (!handle) {
            return;
        }
        const th = handle.closest('th');
        th.style.width = '';
        const widths = loadLayout().widths ?? {};
        delete widths[th.dataset.kCol];
        saveLayout({ widths });
    }

    let dragged = null;

    function onDragStart(event) {
        const th = event.target.closest?.('th[data-k-col][draggable="true"]');
        if (!th || event.target.closest('[data-k-resize]')) {
            return;
        }
        dragged = th.dataset.kCol;
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', dragged);
        th.dataset.state = 'dragging';
    }

    function onDragOver(event) {
        const th = event.target.closest?.('th[data-k-col]');
        if (dragged && th && th.dataset.kCol !== dragged) {
            event.preventDefault();
            event.dataTransfer.dropEffect = 'move';
        }
    }

    function onDrop(event) {
        const th = event.target.closest?.('th[data-k-col]');
        if (!dragged || !th || th.dataset.kCol === dragged) {
            return;
        }
        event.preventDefault();
        const rect = th.getBoundingClientRect();
        const after = event.clientX > rect.left + rect.width / 2;
        const before = after ? th.nextElementSibling?.dataset.kCol ?? null : th.dataset.kCol;
        moveColumn(dragged, before);
        saveLayout({ order: headers().map(h => h.dataset.kCol) });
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

    function exportCsv() {
        const columns = headers().filter(th => !th.hidden);
        const lines = [columns.map(th => csvField(th.dataset.kLabel ?? th.textContent.trim())).join(',')];
        for (const row of dataRows().filter(r => !r.hidden)) {
            lines.push(columns.map(th => {
                const cell = cellOf(row, th.dataset.kCol);
                return csvField(cell?.dataset.kValue ?? cell?.dataset.kText ?? cell?.textContent.trim());
            }).join(','));
        }
        const blob = new Blob(['﻿', lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
        const link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        link.download = `${root.dataset.kExportName || 'grid'}.csv`;
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 1000);
    }

    // ── Wiring ──

    function on(target, type, handler, options) {
        target.addEventListener(type, handler, options);
        cleanups.push(() => target.removeEventListener(type, handler, options));
    }

    on(root, 'click', event => {
        if (event.target.closest('[data-k-export]')) {
            exportCsv();
            return;
        }
        onSortClick(event);
        if (!event.defaultPrevented) {
            onPageClick(event);
        }
        if (!event.defaultPrevented) {
            onRowAction(event);
        }
        if (!event.defaultPrevented) {
            onCellClick(event);
        }
    });
    on(root, 'input', onFilterInput);
    on(root, 'change', event => {
        onColumnToggle(event);
        onSelectionChange(event);
        onEditorChange(event);
    });
    on(root, 'submit', onFilterSubmit);
    on(root, 'keydown', event => {
        onEditorKeyDown(event);
        if (!event.defaultPrevented) {
            onGridKeyDown(event);
        }
    });
    on(root, 'focusout', onFocusOut);
    on(root, 'focusin', onCellFocus);
    on(root, 'pointerdown', onResizeStart);
    on(root, 'dblclick', onResizeReset);
    on(root, 'dragstart', onDragStart);
    on(root, 'dragover', onDragOver);
    on(root, 'drop', onDrop);
    on(root, 'dragend', onDragEnd);

    const picker = root.querySelector('[data-k-columns-button]');
    const pickerPopover = picker && document.getElementById(picker.getAttribute('popovertarget'));
    if (pickerPopover) {
        cleanups.push(follow(pickerPopover, picker, { placement: 'bottom-end' }));
    }

    function refresh() {
        revealScriptedControls();
        applyLayout();
        showSelection();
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
