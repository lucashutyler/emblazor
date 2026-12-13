export function init(dialog) {
    const dismissible = dialog.hasAttribute('data-k-dismissible');

    if (dialog.hasAttribute('data-k-show-modal') && !dialog.matches(':modal')) {
        dialog.close();
        dialog.showModal();
    }

    const onClick = event => {
        // A click whose target is the <dialog> itself landed on the backdrop, outside the content box.
        if (dismissible && event.target === dialog) {
            dialog.close();
        }
    };
    const onCancel = event => {
        if (!dismissible) {
            event.preventDefault();
        }
    };
    const onSubmitted = () => {
        if (dialog.hasAttribute('data-k-close-on-submit')) {
            dialog.close('submitted');
        }
    };

    dialog.addEventListener('click', onClick);
    dialog.addEventListener('cancel', onCancel);
    dialog.addEventListener('k:submitted', onSubmitted);
    return {
        dispose() {
            dialog.removeEventListener('click', onClick);
            dialog.removeEventListener('cancel', onCancel);
            dialog.removeEventListener('k:submitted', onSubmitted);
        },
    };
}
