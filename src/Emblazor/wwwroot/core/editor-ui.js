import { classList, slot, strings, template } from './dom.js';
import { anchor } from './popover.js';

/** Opens a menu next to an element. `groups` hold `[label, run]` pairs; a divider goes between them. */
export function openMenu(host, anchorElement, groups, classes) {
    const opener = anchorElement instanceof Element ? anchorElement : null;
    const menu = document.createElement('div');
    menu.popover = 'auto';
    menu.className = classes.menu ?? '';
    menu.dataset.ePopover = '';
    menu.setAttribute('role', 'menu');
    groups.forEach((group, i) => {
        if (i > 0) {
            const divider = document.createElement('div');
            divider.className = classes.menuDivider ?? '';
            divider.setAttribute('role', 'separator');
            menu.append(divider);
        }
        for (const [label, run] of group) {
            const item = button(label, classes.menuItem, () => {
                menu.hidePopover();
                run();
            });
            item.setAttribute('role', 'menuitem');
            item.tabIndex = -1;
            menu.append(item);
        }
    });
    menu.addEventListener('keydown', event => {
        if (event.key === 'Tab') {
            // Focus goes back first, so that Tab moves on from what opened the menu.
            menu.hidePopover();
            opener?.focus();
            return;
        }
        const items = [...menu.querySelectorAll('[role="menuitem"]')];
        const at = items.indexOf(document.activeElement);
        const to = { ArrowDown: at + 1, ArrowUp: at - 1, Home: 0, End: items.length - 1 }[event.key];
        if (to !== undefined) {
            event.preventDefault();
            items[(to + items.length) % items.length].focus();
        }
    });
    menu.addEventListener('toggle', event => {
        if (event.newState === 'closed') {
            opener?.setAttribute('aria-expanded', 'false');
            menu.remove();
        }
    });
    host.append(menu);
    menu.showPopover();
    opener?.setAttribute('aria-haspopup', 'menu');
    opener?.setAttribute('aria-expanded', 'true');
    anchor(menu, anchorElement);
    menu.querySelector('[role="menuitem"]').focus();
    return menu;
}

/**
 * Makes a toolbar one tab stop, with Left, Right, Home and End moving between its controls as ARIA's toolbar pattern
 * has it. Controls come and go or are disabled as the document changes, so the stop is chosen again when they do.
 */
export function toolbarKeys(toolbar, signal) {
    const controls = () => [...toolbar.querySelectorAll('button, select, input')];
    const usable = control => !control.disabled && control.checkVisibility();
    let current = null;
    const settle = () => {
        const all = controls();
        const stop = current && all.includes(current) && usable(current) ? current : all.find(usable);
        for (const control of all) {
            control.tabIndex = control === stop ? 0 : -1;
        }
    };
    toolbar.addEventListener('focusin', event => {
        current = event.target;
        settle();
    }, { signal });
    toolbar.addEventListener('keydown', event => {
        const list = controls().filter(usable);
        const at = list.indexOf(event.target);
        const forward = getComputedStyle(toolbar).direction === 'rtl' ? -1 : 1;
        const to = { ArrowRight: at + forward, ArrowLeft: at - forward, Home: 0, End: list.length - 1 }[event.key];
        if (at < 0 || to === undefined || event.altKey || event.ctrlKey || event.metaKey) {
            return;
        }
        event.preventDefault();
        list[(to + list.length) % list.length].focus();
    }, { signal });
    const observer = new MutationObserver(settle);
    observer.observe(toolbar, { subtree: true, childList: true, attributes: true, attributeFilter: ['disabled', 'hidden'] });
    signal.addEventListener('abort', () => observer.disconnect());
    settle();
}

export function button(label, classes, onClick) {
    const created = document.createElement('button');
    created.type = 'button';
    created.className = classes ?? '';
    created.textContent = label;
    created.addEventListener('click', onClick);
    return created;
}

/** Asks for a line of text. Resolves to null when cancelled. `check(value)` returns what is wrong with it, or null. */
export function ask({ title, value = '', inputClass, confirm, check = () => null }) {
    const dialog = template('confirm');
    if (!dialog) {
        return Promise.resolve(window.prompt(title, value));
    }
    slot(dialog, 'title').textContent = title;
    const input = document.createElement('input');
    input.className = classList(inputClass).join(' ');
    input.value = value;
    input.setAttribute('aria-label', title);
    const error = document.createElement('div');
    error.setAttribute('role', 'alert');
    slot(dialog, 'message').replaceChildren(input, error);
    const accept = slot(dialog, 'confirm');
    accept.textContent = confirm;
    slot(dialog, 'cancel').textContent = strings().cancel;
    const refuse = event => {
        const problem = check(input.value);
        error.textContent = problem ?? '';
        if (problem) {
            event.preventDefault();
            input.focus();
        }
        return problem !== null;
    };
    accept.addEventListener('click', refuse);
    input.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.isComposing) {
            event.preventDefault();
            refuse(event) || dialog.close('confirm');
        }
    });
    document.body.append(dialog);
    dialog.showModal();
    input.focus();
    input.select();
    return new Promise(resolve => {
        dialog.addEventListener('close', () => {
            resolve(dialog.returnValue === 'confirm' ? input.value : null);
            dialog.remove();
        }, { once: true });
    });
}

export function chooseFile(accept, onChosen) {
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = accept;
    input.addEventListener('change', () => input.files[0] && onChosen(input.files[0]));
    input.click();
}
