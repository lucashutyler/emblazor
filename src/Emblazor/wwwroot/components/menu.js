import { pending, sendAction } from '../core/action.js';
import { confirmAction } from '../core/confirm.js';
import { roving } from '../core/focus.js';
import { follow } from '../core/popover.js';

const ITEM = '[role="menuitem"]';
const TYPEAHEAD_RESET = 600;

/**
 * EMenu: the WAI-ARIA menu button pattern on top of a Popover-API popover. Arrow keys, Home, End and typeahead
 * move between items; Escape closes the menu and returns focus to the trigger; action items post through the
 * menu's form.
 */
export function init(root) {
    const trigger = root.querySelector('[data-e-menu-trigger]');
    const menu = root.querySelector('[data-e-menu-content]');
    // The menu roles promise arrow keys and typeahead, so they appear only once this module provides them.
    trigger.setAttribute('aria-haspopup', 'menu');
    menu.setAttribute('role', 'menu');
    for (const item of menu.querySelectorAll('[data-e-menu-item]')) {
        item.setAttribute('role', 'menuitem');
    }
    const rove = roving(menu, ITEM);
    const unfollow = follow(menu, trigger, { placement: 'bottom-start' });
    let typed = '';
    let typedAt = 0;

    const isOpen = () => menu.matches(':popover-open');
    const items = () => [...menu.querySelectorAll(ITEM)].filter(item => item.getAttribute('aria-disabled') !== 'true' && !item.closest('[hidden]'));

    function open(edge) {
        if (!isOpen()) {
            menu.showPopover({ source: trigger });
        }
        focusEdge(edge);
    }

    function close(returnFocus) {
        if (isOpen()) {
            menu.hidePopover();
        }
        if (returnFocus) {
            trigger.focus();
        }
    }

    function focusEdge(edge) {
        const list = items();
        const target = edge === 'last' ? list.at(-1) : list[0];
        if (target) {
            rove.focus(target);
        }
    }

    function typeahead(key) {
        const now = Date.now();
        typed = (now - typedAt > TYPEAHEAD_RESET ? '' : typed) + key.toLocaleLowerCase();
        typedAt = now;
        // Pressing the same letter again cycles through the items that start with it.
        const search = [...typed].every(c => c === typed[0]) ? typed[0] : typed;
        const list = items();
        const current = list.indexOf(document.activeElement);
        const from = search.length === 1 ? current + 1 : Math.max(current, 0);
        const match = [...list.slice(from), ...list.slice(0, from)].find(item => item.textContent.trim().toLocaleLowerCase().startsWith(search));
        if (match) {
            rove.focus(match);
        }
    }

    const onToggle = event => {
        const opened = event.newState === 'open';
        trigger.setAttribute('aria-expanded', String(opened));
        // A click on the trigger opens the popover natively; the keyboard paths in open() have already moved focus.
        if (opened && !menu.contains(document.activeElement)) {
            focusEdge('first');
        }
    };

    const onTriggerKeyDown = event => {
        if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
            event.preventDefault();
            open(event.key === 'ArrowUp' ? 'last' : 'first');
        }
    };

    const onMenuKeyDown = event => {
        if (event.key === 'Escape') {
            // Handled here rather than by the popover's own close request, so a dialog around the menu stays open.
            event.preventDefault();
            event.stopPropagation();
            close(true);
        } else if (event.key === 'Tab') {
            close(false);
        } else if (event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
            // Space chooses the focused item, unless it continues a typeahead search.
            if (event.key === ' ' && Date.now() - typedAt > TYPEAHEAD_RESET) {
                // Buttons do that themselves; links only answer to Enter.
                const item = event.target.closest(ITEM);
                if (item instanceof HTMLAnchorElement) {
                    event.preventDefault();
                    item.click();
                }
                return;
            }
            event.preventDefault();
            typeahead(event.key);
        }
    };

    const onPointerMove = event => {
        const item = event.target.closest(ITEM);
        if (item && item !== document.activeElement && items().includes(item)) {
            rove.focus(item);
        }
    };

    const onClick = async event => {
        const item = event.target.closest(ITEM);
        if (!item || !menu.contains(item)) {
            return;
        }
        if (item.getAttribute('aria-disabled') === 'true') {
            event.preventDefault();
            return;
        }
        const action = item.dataset.eMenuAction;
        if (!action) {
            close(false);
            return;
        }
        event.preventDefault();
        close(true);
        if (item.dataset.eConfirm && !(await confirmAction({ message: item.dataset.eConfirm, danger: item.dataset.variant === 'danger' }))) {
            return;
        }
        if (!trigger.hasAttribute('data-pending')) {
            await pending(trigger, sendAction(item.form, { 'e.item': action }));
        }
    };

    const onFocusOut = event => {
        if (isOpen() && event.relatedTarget && !menu.contains(event.relatedTarget) && event.relatedTarget !== trigger) {
            close(false);
        }
    };

    trigger.setAttribute('aria-expanded', String(isOpen()));
    menu.addEventListener('toggle', onToggle);
    menu.addEventListener('keydown', onMenuKeyDown);
    menu.addEventListener('pointermove', onPointerMove);
    menu.addEventListener('click', onClick);
    menu.addEventListener('focusout', onFocusOut);
    trigger.addEventListener('keydown', onTriggerKeyDown);

    return {
        dispose() {
            rove.dispose();
            unfollow();
            menu.removeEventListener('toggle', onToggle);
            menu.removeEventListener('keydown', onMenuKeyDown);
            menu.removeEventListener('pointermove', onPointerMove);
            menu.removeEventListener('click', onClick);
            menu.removeEventListener('focusout', onFocusOut);
            trigger.removeEventListener('keydown', onTriggerKeyDown);
        },
    };
}
