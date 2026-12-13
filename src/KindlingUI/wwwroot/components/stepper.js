const shownSteps = new Map();

/**
 * KStepper: Back and Next are plain links, so enhanced navigation does the work. When it lands on another
 * step, focus moves to that step's content so keyboard and screen reader users continue from there.
 */
export function init(root) {
    const key = `${location.pathname}:${root.dataset.kId}`;

    function check() {
        const step = root.dataset.kStep;
        const previous = shownSteps.get(key);
        shownSteps.set(key, step);
        if (previous === undefined || previous === step) {
            return;
        }
        const active = document.activeElement;
        if (!active || active === document.body || root.contains(active)) {
            root.querySelector('[data-k-step-panel]')?.focus();
        }
    }

    check();
    return { update: check };
}
