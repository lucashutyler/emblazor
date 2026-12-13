import { roving } from '../core/focus.js';

/**
 * KTabs: switches panels in the browser instead of following the tab links, keeps the URL in step with
 * history.replaceState, and adds arrow-key, Home and End navigation that selects as it moves.
 */
export function init(root) {
    const list = root.querySelector(':scope > [role="tablist"]');
    const queryKey = root.dataset.kQueryKey;
    const defaultTab = root.dataset.kDefaultTab;
    const tabs = () => [...list.querySelectorAll(':scope > [role="tab"]')];
    const panelOf = tab => root.querySelector(`:scope > #${CSS.escape(tab.getAttribute('aria-controls'))}`);
    const isSelected = tab => tab.getAttribute('aria-selected') === 'true';

    function syncTabStops() {
        for (const tab of tabs()) {
            tab.tabIndex = isSelected(tab) ? 0 : -1;
        }
    }

    function select(tab) {
        if (tab.getAttribute('aria-disabled') === 'true' || isSelected(tab)) {
            return;
        }
        for (const other of tabs()) {
            const selected = other === tab;
            other.setAttribute('aria-selected', String(selected));
            other.tabIndex = selected ? 0 : -1;
            const panel = panelOf(other);
            if (panel) {
                panel.hidden = !selected;
            }
        }
        const url = new URL(location.href);
        if (tab.dataset.kTab === defaultTab) {
            url.searchParams.delete(queryKey);
        } else {
            url.searchParams.set(queryKey, tab.dataset.kTab);
        }
        history.replaceState(history.state, '', url);
    }

    const onClick = event => {
        const tab = event.target.closest('[role="tab"]');
        if (tab?.parentElement !== list || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
            return;
        }
        event.preventDefault();
        select(tab);
    };

    const keyboard = roving(list, '[role="tab"]', { orientation: 'horizontal', onMove: select });
    syncTabStops();
    list.addEventListener('click', onClick);

    return {
        update: syncTabStops,
        dispose() {
            keyboard.dispose();
            list.removeEventListener('click', onClick);
        },
    };
}
