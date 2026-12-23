import { roving } from '../core/focus.js';

/**
 * ETabs: switches panels in the browser instead of following the tab links, keeps the URL in step with
 * history.replaceState, and adds arrow-key, Home and End navigation that selects as it moves.
 */
export function init(root) {
    const list = root.querySelector(':scope > [data-e-tab-list]');
    const queryKey = root.dataset.eQueryKey;
    const defaultTab = root.dataset.eDefaultTab;
    const tabs = () => [...list.querySelectorAll(':scope > [data-e-tab]')];
    const panelOf = tab => root.querySelector(`:scope > #${CSS.escape(tab.getAttribute('aria-controls'))}`);
    const isSelected = tab => tab.getAttribute('aria-selected') === 'true';

    // The tab roles promise arrow keys, so the links and their panels get them only once this module provides those.
    function addTabRoles() {
        list.setAttribute('role', 'tablist');
        for (const tab of tabs()) {
            tab.setAttribute('role', 'tab');
            tab.setAttribute('aria-selected', String(tab.hasAttribute('data-selected')));
            tab.removeAttribute('aria-current');
        }
        for (const panel of root.querySelectorAll(':scope > [data-e-tab-panel]')) {
            panel.setAttribute('role', 'tabpanel');
            panel.setAttribute('aria-labelledby', panel.dataset.eTabPanel);
            panel.tabIndex = 0;
        }
    }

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
            other.toggleAttribute('data-selected', selected);
            other.tabIndex = selected ? 0 : -1;
            const panel = panelOf(other);
            if (panel) {
                panel.hidden = !selected;
            }
        }
        const url = new URL(location.href);
        if (tab.dataset.eTab === defaultTab) {
            url.searchParams.delete(queryKey);
        } else {
            url.searchParams.set(queryKey, tab.dataset.eTab);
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

    // Tabs are links, which only answer to Enter; a tab is expected to answer to Space too.
    const onKeyDown = event => {
        const tab = event.target.closest('[role="tab"]');
        if (event.key === ' ' && tab?.parentElement === list) {
            event.preventDefault();
            select(tab);
        }
    };

    addTabRoles();
    const keyboard = roving(list, '[role="tab"]', { orientation: 'horizontal', onMove: select });
    syncTabStops();
    list.addEventListener('click', onClick);
    list.addEventListener('keydown', onKeyDown);

    return {
        update() {
            addTabRoles();
            syncTabStops();
        },
        dispose() {
            keyboard.dispose();
            list.removeEventListener('click', onClick);
            list.removeEventListener('keydown', onKeyDown);
        },
    };
}
