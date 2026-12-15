import { fetchRegions } from '../core/action.js';

const shownSteps = new Map();

/**
 * EStepper: Back, Next and the step links are plain links that work without JavaScript. With it, the server renders
 * just the stepper for the link's URL, which is swapped in and added to history. When another step shows, focus
 * moves to its content so keyboard and screen reader users continue from there.
 */
export function init(root) {
    const key = `${location.pathname}:${root.dataset.eId}`;
    let loading = null;

    function check() {
        const step = root.dataset.eStep;
        const previous = shownSteps.get(key);
        shownSteps.set(key, step);
        if (previous === undefined || previous === step) {
            return;
        }
        const active = document.activeElement;
        if (!active || active === document.body || root.contains(active)) {
            root.querySelector('[data-e-step-panel]')?.focus();
        }
    }

    async function onClick(event) {
        const link = event.target.closest('a[data-e-step-back], a[data-e-step-next], [data-e-steps] a');
        if (!link || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
            return;
        }
        const url = new URL(link.href);
        if (url.origin !== location.origin || url.pathname !== location.pathname) {
            return;
        }
        event.preventDefault();
        loading?.abort();
        const controller = new AbortController();
        loading = controller;
        root.setAttribute('aria-busy', 'true');
        const result = await fetchRegions([root], url, { signal: controller.signal });
        if (result.aborted) {
            return;
        }
        loading = null;
        root.removeAttribute('aria-busy');
        if (result.ok && !result.redirect) {
            history.pushState(null, '', url);
        }
    }

    root.addEventListener('click', onClick);
    check();
    return {
        update: check,
        dispose() {
            loading?.abort();
            root.removeEventListener('click', onClick);
        },
    };
}
