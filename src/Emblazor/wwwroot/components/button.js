import { pending, sendAction } from '../core/action.js';
import { confirmAction } from '../core/confirm.js';

export function init(button) {
    const onClick = async event => {
        const message = button.dataset.eConfirm;
        const form = button.form;
        const isAction = form?.hasAttribute('data-e-form');
        if (!message && !isAction) {
            return;
        }
        event.preventDefault();
        if (button.hasAttribute('data-pending')) {
            return;
        }
        if (message) {
            const confirmed = await confirmAction({
                title: button.dataset.eConfirmTitle,
                message,
                danger: button.hasAttribute('data-e-confirm-danger'),
            });
            if (!confirmed) {
                return;
            }
        }
        if (isAction) {
            await pending(button, sendAction(form));
        } else if (form) {
            form.requestSubmit(button.type === 'submit' ? button : undefined);
        }
    };

    button.addEventListener('click', onClick);
    return { dispose: () => button.removeEventListener('click', onClick) };
}
