/**
 * EAppShell: closes the drawer when a link in it is followed, on a backdrop click (where `closedby` isn't
 * supported), after enhanced navigation and when the shell grows wide enough for the persistent sidebar.
 * With a sticky header it measures the header, so the sidebar sticks right below it. The skip link focuses
 * main itself, because Blazor intercepts same-page fragment links and only scrolls.
 */
export function init(root) {
    const header = () => root.querySelector(':scope > [data-e-shell-header]');
    const menuButton = () => header()?.querySelector(':scope > [data-e-shell-menu]');
    const drawer = () => root.querySelector(':scope > [data-e-shell-body] > [data-e-shell-sidebar]');

    function closeDrawer() {
        const dialog = drawer();
        if (!dialog?.matches(':modal')) {
            return;
        }
        if (!dialog.open) {
            // Blazor's DOM merge can remove the open attribute, which leaves the dialog modal and the page inert.
            dialog.setAttribute('open', '');
        }
        dialog.close();
    }

    function onClick(event) {
        if (event.target.closest('[data-e-shell-skip]')?.parentElement === root) {
            event.preventDefault();
            root.querySelector(':scope > [data-e-shell-body] > [data-e-shell-content] > [data-e-shell-main]').focus();
            return;
        }
        const dialog = drawer();
        if (!dialog?.matches(':modal') || !dialog.contains(event.target)) {
            return;
        }
        if (event.target === dialog) {
            closeDrawer();
            return;
        }
        const followsLink = event.target.closest('a[href]') && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey;
        if (followsLink) {
            closeDrawer();
        }
    }

    function layout() {
        const bar = header();
        if (bar && root.hasAttribute('data-sticky')) {
            root.style.setProperty('--e-app-shell-header-height', `${bar.offsetHeight}px`);
        }
        const button = menuButton();
        if (button && !button.checkVisibility()) {
            closeDrawer();
        }
    }

    const observer = new ResizeObserver(layout);

    function observe() {
        observer.disconnect();
        observer.observe(root);
        const bar = header();
        if (bar) {
            observer.observe(bar);
        }
    }

    root.addEventListener('click', onClick);
    observe();

    return {
        update() {
            closeDrawer();
            observe();
            layout();
        },
        dispose() {
            observer.disconnect();
            root.removeEventListener('click', onClick);
        },
    };
}
