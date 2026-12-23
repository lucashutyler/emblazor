import { actionForm, sendAction } from '../core/action.js';
import { announce } from '../core/announce.js';
import { setFlag, strings } from '../core/dom.js';
import { fill } from '../core/format.js';
import { latestWins } from '../core/latest.js';
import { parseElement } from '../core/morph.js';

const TYPEAHEAD_RESET = 700;

/**
 * ETreeView: the WAI-ARIA tree keyboard model over nested details elements (roving focus, arrows, Home/End,
 * Enter/Space, `*` and typeahead), selection reporting, and lazy children rendered on the server.
 */
export function init(tree) {
    const form = actionForm(tree);
    const selectable = tree.hasAttribute('data-e-selection');
    let typed = '';
    let typedAt = 0;
    const queue = latestWins();
    let confirmed = null;

    const items = scope => [...scope.querySelectorAll('[role="treeitem"]')];
    const branchOf = item => item.querySelector(':scope > details');
    const rowOf = item => item.querySelector(':scope > [data-e-row], :scope > details > [data-e-row]');
    const inputOf = item => item.querySelector(':scope > [data-e-select]');
    const parentOf = item => {
        const parent = item.parentElement.closest('[role="treeitem"]');
        return parent && tree.contains(parent) ? parent : null;
    };
    const labelText = item => (rowOf(item)?.querySelector('[data-e-label]')?.textContent ?? '').trim().toLocaleLowerCase();

    function visibleItems() {
        return items(tree).filter(item => {
            for (let parent = parentOf(item); parent; parent = parentOf(parent)) {
                if (!branchOf(parent).open) {
                    return false;
                }
            }
            return true;
        });
    }

    // The tree roles promise arrow keys and typeahead, so they appear only once this module provides them.
    function addTreeRoles(scope) {
        tree.setAttribute('role', 'tree');
        if (tree.dataset.eSelection === 'multiple') {
            tree.setAttribute('aria-multiselectable', 'true');
        }
        for (const group of [...(scope.matches('[data-e-group]') ? [scope] : []), ...scope.querySelectorAll('[data-e-group]')]) {
            group.setAttribute('role', 'group');
        }
        for (const placeholder of scope.querySelectorAll('[data-e-placeholder] > li')) {
            placeholder.setAttribute('role', 'none');
        }
        for (const item of scope.querySelectorAll('[data-e-node]')) {
            item.setAttribute('role', 'treeitem');
            item.setAttribute('aria-level', item.dataset.eLevel);
            const branch = branchOf(item);
            if (branch && !item.hasAttribute('data-e-empty')) {
                item.setAttribute('aria-expanded', String(branch.open));
            }
            const input = selectable ? inputOf(item) : null;
            if (input) {
                item.setAttribute('aria-selected', String(input.checked));
            }
        }
    }

    function prepare(scope) {
        addTreeRoles(scope);
        for (const control of scope.querySelectorAll('summary[data-e-row], [data-e-select], [data-e-load]')) {
            control.tabIndex = -1;
        }
        for (const item of items(scope)) {
            // Enter follows a row's first link, so it needs no tab stop of its own.
            const link = rowOf(item)?.querySelector('a[href]:not([data-e-load])');
            if (link) {
                link.tabIndex = -1;
            }
            if (!item.hasAttribute('tabindex')) {
                item.tabIndex = -1;
            }
        }
    }

    function ensureTabStop() {
        const visible = visibleItems();
        const current = visible.find(item => item.tabIndex === 0);
        if (current) {
            return;
        }
        for (const item of items(tree)) {
            item.tabIndex = -1;
        }
        const first = visible.find(item => item.getAttribute('aria-selected') === 'true') ?? visible[0];
        if (first) {
            first.tabIndex = 0;
        }
    }

    function focusItem(item) {
        for (const other of tree.querySelectorAll('[role="treeitem"][tabindex="0"]')) {
            other.tabIndex = -1;
        }
        item.tabIndex = 0;
        item.focus();
    }

    function setOpen(item, open) {
        const branch = branchOf(item);
        if (branch && branch.open !== open && !item.hasAttribute('data-e-empty')) {
            branch.open = open;
        }
    }

    // ── Lazy children ──

    async function loadChildren(item) {
        if (!form || item.dataset.state === 'loading') {
            return;
        }
        const placeholder = branchOf(item).querySelector(':scope > [data-e-placeholder]');
        const link = placeholder?.querySelector('[data-e-load]');
        const linkText = link?.textContent;
        if (link) {
            link.textContent = tree.dataset.eLoading;
        }
        item.dataset.state = 'loading';
        item.setAttribute('aria-busy', 'true');

        const result = await sendAction(form, {
            'e.action': 'expand',
            'e.key': item.dataset.eKey,
            'e.level': item.getAttribute('aria-level'),
        });
        delete item.dataset.state;
        item.removeAttribute('aria-busy');

        const group = result.ok && result.region ? parseElement(result.region) : null;
        if (!group || !placeholder?.isConnected) {
            if (link) {
                link.textContent = linkText;
            }
            setOpen(item, false);
            return;
        }

        prepare(group);
        placeholder.replaceWith(group);
        globalThis.__emblazor?.settle(group);
        item.removeAttribute('data-e-lazy');
        const loaded = group.querySelectorAll(':scope > [role="treeitem"]').length;
        const { oneItemLoaded, itemsLoaded, culture } = strings();
        announce(loaded === 1 ? oneItemLoaded : fill(itemsLoaded, culture, loaded));
        if (loaded === 0) {
            item.setAttribute('data-e-empty', '');
            item.removeAttribute('aria-expanded');
            rowOf(item).querySelector('[data-e-toggle]').textContent = '';
        }
    }

    function onToggle(event) {
        const branch = event.target;
        const item = branch.parentElement;
        if (!(branch instanceof HTMLDetailsElement) || item?.getAttribute('role') !== 'treeitem' || !tree.contains(item) || item.hasAttribute('data-e-empty')) {
            return;
        }
        item.setAttribute('aria-expanded', String(branch.open));
        if (branch.open && item.hasAttribute('data-e-lazy')) {
            loadChildren(item);
        }
        if (!branch.open && branch.querySelector('[role="treeitem"][tabindex="0"]')) {
            const hadFocus = branch.contains(document.activeElement);
            for (const inner of branch.querySelectorAll('[role="treeitem"][tabindex="0"]')) {
                inner.tabIndex = -1;
            }
            item.tabIndex = 0;
            if (hadFocus) {
                item.focus();
            }
        }
    }

    // ── Selection ──

    const selectInputs = () => [...tree.querySelectorAll('[data-e-select]')];

    function showSelection() {
        for (const input of selectInputs()) {
            const item = input.closest('[role="treeitem"]');
            item.setAttribute('aria-selected', String(input.checked));
            setFlag(rowOf(item), 'data-selected', input.checked);
        }
    }

    const selectedKeys = () => selectInputs().filter(input => input.checked).map(input => input.value);

    function onChange(event) {
        if (!event.target.matches?.('[data-e-select]') || !tree.contains(event.target)) {
            return;
        }
        // Items still carry the selection as last shown, which is what the server has before the first report.
        const shown = selectInputs().filter(input => input.closest('[role="treeitem"]').getAttribute('aria-selected') === 'true');
        confirmed ??= new Set(shown.map(input => input.value));
        showSelection();
        if (!form || !tree.hasAttribute('data-e-report-selection')) {
            return;
        }
        queue(async superseded => {
            const keys = selectedKeys();
            const result = await sendAction(form, { 'e.action': 'select' }, { optimistic: true });
            if (result.ok) {
                confirmed = new Set(keys);
            } else if (!superseded() && confirmed) {
                for (const input of selectInputs()) {
                    input.checked = confirmed.has(input.value);
                }
                showSelection();
            }
        });
    }

    // ── Keyboard and pointer ──

    function activate(item) {
        const input = inputOf(item);
        if (selectable && input) {
            if (!(input.type === 'radio' && input.checked)) {
                input.click();
            }
        } else if (branchOf(item)) {
            setOpen(item, !branchOf(item).open);
        }
    }

    function typeahead(item, visible, key) {
        const now = Date.now();
        typed = now - typedAt > TYPEAHEAD_RESET ? key : typed + key;
        typedAt = now;
        const needle = typed.toLocaleLowerCase();
        const start = visible.indexOf(item) + (typed.length === 1 ? 1 : 0);
        const match = [...visible.slice(start), ...visible.slice(0, start)].find(other => labelText(other).startsWith(needle));
        if (match) {
            focusItem(match);
        }
    }

    function onKeyDown(event) {
        const item = event.target;
        if (item.getAttribute?.('role') !== 'treeitem' || !tree.contains(item) || event.altKey || event.ctrlKey || event.metaKey) {
            return;
        }
        const visible = visibleItems();
        const index = visible.indexOf(item);
        const branch = branchOf(item);
        // Right opens a branch and Left closes it where text runs left to right, and the other way round where it doesn't.
        const rtl = getComputedStyle(tree).direction === 'rtl';
        const key = rtl ? { ArrowLeft: 'ArrowRight', ArrowRight: 'ArrowLeft' }[event.key] ?? event.key : event.key;
        switch (key) {
            case 'ArrowDown':
                if (visible[index + 1]) {
                    focusItem(visible[index + 1]);
                }
                break;
            case 'ArrowUp':
                if (index > 0) {
                    focusItem(visible[index - 1]);
                }
                break;
            case 'ArrowRight':
                if (branch && !branch.open) {
                    setOpen(item, true);
                } else if (branch) {
                    const child = branch.querySelector(':scope > [role="group"] > [role="treeitem"]');
                    if (child) {
                        focusItem(child);
                    }
                }
                break;
            case 'ArrowLeft':
                if (branch?.open && !item.hasAttribute('data-e-empty')) {
                    setOpen(item, false);
                } else if (parentOf(item)) {
                    focusItem(parentOf(item));
                }
                break;
            case 'Home':
                focusItem(visible[0]);
                break;
            case 'End':
                focusItem(visible.at(-1));
                break;
            case 'Enter': {
                const link = rowOf(item)?.querySelector('a[href]:not([data-e-load])');
                if (link) {
                    link.click();
                } else {
                    activate(item);
                }
                break;
            }
            case ' ':
                activate(item);
                break;
            case '*':
                for (const sibling of item.parentElement.children) {
                    if (sibling.getAttribute('role') === 'treeitem') {
                        setOpen(sibling, true);
                    }
                }
                break;
            default:
                if (event.key.length !== 1) {
                    return;
                }
                typeahead(item, visible, event.key);
        }
        event.preventDefault();
    }

    function onClick(event) {
        const item = event.target.closest('[role="treeitem"]');
        if (!item || !tree.contains(item)) {
            return;
        }
        if (event.target.closest('[data-e-load]')) {
            event.preventDefault();
            loadChildren(item);
        }
        if (!event.target.closest('a[href]:not([data-e-load]), button')) {
            focusItem(item);
        }
    }

    function onFocusIn(event) {
        if (event.target.getAttribute?.('role') === 'treeitem') {
            setFlag(rowOf(event.target), 'data-focus-visible', event.target.matches(':focus-visible'));
        }
    }

    function onFocusOut(event) {
        if (event.target.getAttribute?.('role') === 'treeitem') {
            setFlag(rowOf(event.target), 'data-focus-visible', false);
        }
    }

    prepare(tree);
    ensureTabStop();

    tree.addEventListener('toggle', onToggle, true);
    tree.addEventListener('keydown', onKeyDown);
    tree.addEventListener('click', onClick);
    tree.addEventListener('change', onChange);
    tree.addEventListener('focusin', onFocusIn);
    tree.addEventListener('focusout', onFocusOut);
    return {
        update() {
            confirmed = null;
            prepare(tree);
            ensureTabStop();
        },
        dispose() {
            tree.removeEventListener('toggle', onToggle, true);
            tree.removeEventListener('keydown', onKeyDown);
            tree.removeEventListener('click', onClick);
            tree.removeEventListener('change', onChange);
            tree.removeEventListener('focusin', onFocusIn);
            tree.removeEventListener('focusout', onFocusOut);
        },
    };
}
