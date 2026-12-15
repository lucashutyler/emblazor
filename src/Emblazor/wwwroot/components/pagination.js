import { fetchRegions } from '../core/action.js';

/**
 * EPagination with a Target: a page link fetches the target ERegion for the link's URL, and this pager too when it's
 * outside that region, swaps them in and records the URL, instead of loading the page. Without the region on the
 * page, links navigate as usual.
 */
export function init(root) {
    let loading = null;

    async function onClick(event) {
        const link = event.target.closest('a[href]');
        if (!link || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
            return;
        }
        const target = document.querySelector(`[data-e-id="${CSS.escape(root.dataset.eTarget)}"]`);
        if (!target) {
            return;
        }
        event.preventDefault();
        loading?.abort();
        const controller = new AbortController();
        loading = controller;
        const url = new URL(link.href);
        target.setAttribute('aria-busy', 'true');
        const result = await fetchRegions(target.contains(root) ? [target] : [target, root], url, { signal: controller.signal });
        if (result.aborted) {
            return;
        }
        loading = null;
        target.removeAttribute('aria-busy');
        if (!result.ok || result.redirect) {
            return;
        }
        history.replaceState(history.state, '', url);
        // From a pager below a long list, the new page would otherwise start above the window.
        if (target.getBoundingClientRect().top < 0) {
            target.scrollIntoView({ block: 'start' });
        }
    }

    root.addEventListener('click', onClick);
    return {
        dispose() {
            loading?.abort();
            root.removeEventListener('click', onClick);
        },
    };
}
