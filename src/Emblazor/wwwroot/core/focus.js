const KEYS = {
    vertical: { next: 'ArrowDown', previous: 'ArrowUp' },
    horizontal: { next: 'ArrowRight', previous: 'ArrowLeft' },
};

/**
 * Roving tabindex for composite widgets (menus, tabs, trees): one item is tabbable and arrow keys,
 * Home and End move between items. Returns a cleanup function.
 */
export function roving(container, itemSelector, { orientation = 'vertical', loop = true, onMove } = {}) {
    const items = () => [...container.querySelectorAll(itemSelector)].filter(item => !item.hidden && !item.closest('[hidden]') && item.getAttribute('aria-disabled') !== 'true');

    const focusItem = (item, items) => {
        for (const other of items) {
            other.tabIndex = other === item ? 0 : -1;
        }
        item.focus();
        onMove?.(item);
    };

    const onKeyDown = event => {
        const list = items();
        const index = list.indexOf(event.target.closest(itemSelector));
        if (index < 0) {
            return;
        }
        let keys = KEYS[orientation];
        if (orientation === 'horizontal' && getComputedStyle(container).direction === 'rtl') {
            keys = { next: keys.previous, previous: keys.next };
        }
        let next = null;
        if (event.key === keys.next) {
            next = list[index + 1] ?? (loop ? list[0] : null);
        } else if (event.key === keys.previous) {
            next = list[index - 1] ?? (loop ? list.at(-1) : null);
        } else if (event.key === 'Home') {
            next = list[0];
        } else if (event.key === 'End') {
            next = list.at(-1);
        }
        if (next) {
            event.preventDefault();
            focusItem(next, list);
        }
    };

    const list = items();
    const current = list.find(item => item.tabIndex === 0) ?? list[0];
    for (const item of list) {
        item.tabIndex = item === current ? 0 : -1;
    }

    container.addEventListener('keydown', onKeyDown);
    return {
        focusFirst: () => {
            const all = items();
            if (all.length) {
                focusItem(all[0], all);
            }
        },
        focus: item => focusItem(item, items()),
        dispose: () => container.removeEventListener('keydown', onKeyDown),
    };
}

const TABBABLE = 'a[href], button:not(:disabled), input:not(:disabled):not([type=hidden]), select:not(:disabled), '
    + 'textarea:not(:disabled), summary, [tabindex]';

/**
 * For an element that's about to go while it holds focus: moves focus to the next thing that can take it, or
 * else the one before, so that it doesn't fall back to the start of the page.
 */
export function focusNear(element) {
    const scope = element.closest('dialog:modal') ?? document.body;
    const candidates = [...scope.querySelectorAll(TABBABLE)]
        .filter(other => !element.contains(other) && other.tabIndex >= 0 && other.checkVisibility({ visibilityProperty: true }));
    const next = candidates.find(other => element.compareDocumentPosition(other) & Node.DOCUMENT_POSITION_FOLLOWING);
    (next ?? candidates.at(-1))?.focus();
}
