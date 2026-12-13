import { classList, slot, strings, template } from './dom.js';

/** Asks for confirmation in a themed modal dialog. Resolves true when confirmed. */
export function confirmAction({ title, message, danger = false }) {
    const dialog = template('confirm');
    if (!dialog) {
        return Promise.resolve(window.confirm(message));
    }
    slot(dialog, 'title').textContent = title || message;
    const messageSlot = slot(dialog, 'message');
    messageSlot.textContent = title ? message : '';
    messageSlot.hidden = !title;
    const confirm = slot(dialog, 'confirm');
    confirm.textContent = strings().confirm;
    slot(dialog, 'cancel').textContent = strings().cancel;
    if (danger && confirm.dataset.kDangerClass) {
        confirm.className = classList(confirm.dataset.kDangerClass).join(' ');
    }

    document.body.append(dialog);
    dialog.showModal();
    return new Promise(resolve => {
        dialog.addEventListener('close', () => {
            resolve(dialog.returnValue === 'confirm');
            dialog.remove();
        }, { once: true });
    });
}
