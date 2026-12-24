/**
 * Positions a popover next to its anchor with fixed coordinates, flipping above when there's no room
 * below. Returns a function that re-positions it, for scroll and resize.
 */
export function anchor(popover, anchorElement, { placement = 'bottom-start', offset = 4, matchWidth = false } = {}) {
    const place = () => {
        const a = anchorElement.getBoundingClientRect();
        popover.style.position = 'fixed';
        popover.style.margin = '0';
        popover.style.inset = 'auto';
        if (matchWidth) {
            popover.style.minWidth = `${a.width}px`;
        }
        const p = popover.getBoundingClientRect();
        let top = placement.startsWith('top') ? a.top - offset - p.height : a.bottom + offset;
        if (top + p.height > window.innerHeight - 4 && a.top - offset - p.height > 4) {
            top = a.top - offset - p.height;
        } else if (top < 4 && a.bottom + offset + p.height < window.innerHeight) {
            top = a.bottom + offset;
        }
        // "start" and "end" follow the anchor's writing direction.
        const alignRight = placement.endsWith('end') !== (getComputedStyle(anchorElement).direction === 'rtl');
        let left = alignRight ? a.right - p.width : a.left;
        left = Math.min(Math.max(left, 4), Math.max(4, window.innerWidth - p.width - 4));
        popover.style.top = `${Math.round(top)}px`;
        popover.style.left = `${Math.round(left)}px`;
    };
    place();
    return place;
}

/** Keeps a popover anchored while it's open. Returns a cleanup function. */
export function follow(popover, anchorElement, options) {
    let place = () => {};
    const reposition = () => place();
    const stop = () => {
        window.removeEventListener('scroll', reposition, true);
        window.removeEventListener('resize', reposition);
    };
    // The toggle event can come after the popover was painted in the wrong place, and before it opens there is
    // nothing to measure. A frame's callbacks run in between: after it opens and before it's painted.
    const onBeforeToggle = event => {
        stop();
        if (event.newState === 'open') {
            requestAnimationFrame(() => {
                if (popover.matches(':popover-open')) {
                    place = anchor(popover, anchorElement, options);
                    window.addEventListener('scroll', reposition, true);
                    window.addEventListener('resize', reposition);
                }
            });
        }
    };
    popover.addEventListener('beforetoggle', onBeforeToggle);
    return () => {
        popover.removeEventListener('beforetoggle', onBeforeToggle);
        stop();
    };
}
