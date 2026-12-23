const SHOW_DELAY = 300;
const HIDE_DELAY = 100;
const OFFSET = 6;
const EDGE = 4;
const FOCUSABLE = 'a[href], button, input, select, textarea, summary, [tabindex]:not([tabindex="-1"]), [contenteditable="true"]';
const OPPOSITE = { top: 'bottom', bottom: 'top', start: 'end', end: 'start' };

/**
 * ETooltip: describes its anchor with aria-describedby and shows in the top layer after a short delay on
 * hover or focus. Escape, blur and leaving hide it; the pointer can move onto the tooltip without losing it.
 */
export function init(root) {
    const tip = root.querySelector(':scope > [data-e-tooltip]');
    const anchor = [...root.querySelectorAll(FOCUSABLE)].find(element => !tip.contains(element))
        ?? [...root.children].find(element => element !== tip);
    if (!anchor) {
        return {};
    }

    describe(anchor, tip.id, true);
    tip.setAttribute('popover', 'manual');
    let timer;

    const isOpen = () => tip.matches(':popover-open');

    function show() {
        clearTimeout(timer);
        if (!isOpen()) {
            timer = setTimeout(open, SHOW_DELAY);
        }
    }

    function open() {
        tip.showPopover();
        place(tip, anchor);
        document.addEventListener('keydown', onKeyDown, true);
        document.addEventListener('pointerdown', onPointerDown, true);
        window.addEventListener('scroll', follow, { capture: true, passive: true });
    }

    function hide() {
        clearTimeout(timer);
        document.removeEventListener('keydown', onKeyDown, true);
        document.removeEventListener('pointerdown', onPointerDown, true);
        window.removeEventListener('scroll', follow, { capture: true });
        if (isOpen()) {
            tip.hidePopover();
        }
    }

    const follow = () => place(tip, anchor);

    function onPointerDown(event) {
        if (!root.contains(event.target)) {
            hide();
        }
    }

    function hideSoon(event) {
        // A finger leaves as soon as it lifts; the tooltip then stays until a touch elsewhere.
        if (event.pointerType === 'touch') {
            return;
        }
        clearTimeout(timer);
        timer = setTimeout(hide, HIDE_DELAY);
    }

    function onKeyDown(event) {
        if (event.key === 'Escape' && isOpen()) {
            // Only the tooltip closes; a dialog it sits in stays open until the next Escape.
            event.preventDefault();
            event.stopPropagation();
            hide();
        }
    }

    const onFocusOut = event => {
        if (!root.contains(event.relatedTarget)) {
            hide();
        }
    };

    root.addEventListener('pointerenter', show);
    root.addEventListener('pointerleave', hideSoon);
    root.addEventListener('focusin', show);
    root.addEventListener('focusout', onFocusOut);

    return {
        dispose() {
            hide();
            root.removeEventListener('pointerenter', show);
            root.removeEventListener('pointerleave', hideSoon);
            root.removeEventListener('focusin', show);
            root.removeEventListener('focusout', onFocusOut);
            describe(anchor, tip.id, false);
        },
    };
}

function describe(anchor, id, on) {
    const ids = new Set((anchor.getAttribute('aria-describedby') ?? '').split(/\s+/).filter(Boolean));
    if (on) {
        ids.add(id);
    } else {
        ids.delete(id);
    }
    if (ids.size) {
        anchor.setAttribute('aria-describedby', [...ids].join(' '));
    } else {
        anchor.removeAttribute('aria-describedby');
    }
}

function place(tip, anchor) {
    tip.style.position = 'fixed';
    tip.style.inset = 'auto';
    tip.style.margin = '0';
    const a = anchor.getBoundingClientRect();
    const t = tip.getBoundingClientRect();
    const rtl = getComputedStyle(anchor).direction === 'rtl';
    const side = physical(tip.dataset.placement ?? 'top', rtl);

    const fits = {
        top: a.top - OFFSET - t.height >= EDGE,
        bottom: a.bottom + OFFSET + t.height <= window.innerHeight - EDGE,
        left: a.left - OFFSET - t.width >= EDGE,
        right: a.right + OFFSET + t.width <= window.innerWidth - EDGE,
    };
    const flipped = physical(OPPOSITE[tip.dataset.placement ?? 'top'], rtl);
    const chosen = fits[side] || !fits[flipped] ? side : flipped;

    let top;
    let left;
    if (chosen === 'top' || chosen === 'bottom') {
        top = chosen === 'top' ? a.top - OFFSET - t.height : a.bottom + OFFSET;
        left = a.left + (a.width - t.width) / 2;
    } else {
        left = chosen === 'left' ? a.left - OFFSET - t.width : a.right + OFFSET;
        top = a.top + (a.height - t.height) / 2;
    }
    left = Math.min(Math.max(left, EDGE), Math.max(EDGE, window.innerWidth - t.width - EDGE));
    top = Math.min(Math.max(top, EDGE), Math.max(EDGE, window.innerHeight - t.height - EDGE));
    tip.style.top = `${Math.round(top)}px`;
    tip.style.left = `${Math.round(left)}px`;
}

function physical(placement, rtl) {
    if (placement === 'start') {
        return rtl ? 'right' : 'left';
    }
    if (placement === 'end') {
        return rtl ? 'left' : 'right';
    }
    return placement;
}
