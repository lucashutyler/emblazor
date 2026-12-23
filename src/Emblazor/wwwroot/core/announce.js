import { topModal } from './dom.js';

const DELAY = 150;

const waiting = new Map();
let timer;

/** The live region for announcements, made ahead of time: screen readers can miss text in a region that just appeared. */
export function announcer() {
    const host = topModal() ?? document.body;
    let region = host.querySelector(':scope > [data-e-announcer]');
    if (!region) {
        region = document.createElement('span');
        region.setAttribute('aria-live', 'polite');
        region.setAttribute('aria-atomic', 'true');
        region.setAttribute('data-e-announcer', '');
        region.setAttribute('data-e-sr-only', '');
        host.append(region);
    }
    return region;
}

/**
 * Tells assistive technology about an outcome the page only shows. Messages that arrive together are read
 * together, and a newer one replaces an earlier one with the same `key`.
 */
export function announce(message, key = message) {
    waiting.delete(key);
    waiting.set(key, message);
    // Cleared first so that the same words are announced again.
    announcer().textContent = '';
    clearTimeout(timer);
    timer = setTimeout(() => {
        announcer().textContent = [...waiting.values()].join(' ');
        waiting.clear();
    }, DELAY);
}
