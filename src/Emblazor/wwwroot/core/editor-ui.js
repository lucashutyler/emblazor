import { classList, slot, strings, template } from './dom.js';
import { anchor } from './popover.js';

/** Opens a menu next to an element. `groups` hold `[label, run]` pairs; a divider goes between them. */
export function openMenu(host, anchorElement, groups, classes) {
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
            menu.remove();
        }
    });
    host.append(menu);
    menu.showPopover();
    anchor(menu, anchorElement);
    menu.querySelector('[role="menuitem"]').focus();
    return menu;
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
