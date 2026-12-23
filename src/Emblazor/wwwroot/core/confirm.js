import { classList, slot, strings, template } from './dom.js';

let asked = 0;

/** Asks for confirmation in a themed modal dialog. Resolves true when confirmed. */
export function confirmAction({ title, message, danger = false }) {
    const dialog = template('confirm');
    if (!dialog) {
        return Promise.resolve(window.confirm(message));
    }
    const titleSlot = slot(dialog, 'title');
    titleSlot.textContent = title || message;
    const messageSlot = slot(dialog, 'message');
    messageSlot.textContent = title ? message : '';
    messageSlot.hidden = !title;
    asked += 1;
    titleSlot.id = `e-confirm-${asked}-title`;
    messageSlot.id = `e-confirm-${asked}-message`;
    dialog.setAttribute('aria-labelledby', titleSlot.id);
    // Without a title the question is the name, and there is nothing further to describe it with.
    dialog.setAttribute('aria-describedby', title ? messageSlot.id : titleSlot.id);
    const confirm = slot(dialog, 'confirm');
    confirm.textContent = strings().confirm;
    const cancel = slot(dialog, 'cancel');
    cancel.textContent = strings().cancel;
    if (danger && confirm.dataset.eDangerClass) {
        confirm.className = classList(confirm.dataset.eDangerClass).join(' ');
    }
    // Enter, pressed twice, must not get through a destructive action.
    (danger ? cancel : confirm).autofocus = true;

    document.body.append(dialog);
    dialog.showModal();
    return new Promise(resolve => {
        dialog.addEventListener('close', () => {
            resolve(dialog.returnValue === 'confirm');
            dialog.remove();
        }, { once: true });
    });
}
