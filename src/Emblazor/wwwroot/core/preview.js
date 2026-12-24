import { strings } from './dom.js';
import { showToast } from './toast.js';

export function isStaticPreview() {
    return document.querySelector('[data-e-static-preview]') !== null;
}

/** A static host answers every query string with the same page, so a link that only changes it says so instead. */
export function explainQueryLink(event) {
    const link = event.target.closest?.('a[href]');
    if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || !isStaticPreview()) {
        return;
    }
    const url = new URL(link.href);
    if (url.origin === location.origin && url.pathname === location.pathname && url.search && url.search !== location.search) {
        event.preventDefault();
        showToast({ message: strings().staticPreviewNeedsServer, level: 'warning' });
    }
}
