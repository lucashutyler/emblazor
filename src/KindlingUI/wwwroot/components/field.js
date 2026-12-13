import { actionForm, pending, sendAction } from '../core/action.js';
import { controlValue, restoreValue, setFieldError } from '../core/fields.js';

/** A standalone field with OnChange: saves its value as soon as it changes. */
export function init(root) {
    const form = actionForm(root);
    const control = root.querySelector('input:not([type=hidden]), textarea, select');
    if (!form || !control) {
        return;
    }
    let saved = controlValue(control);
    let clearState;

    const commit = async () => {
        const value = controlValue(control);
        if (value === saved || root.hasAttribute('data-pending')) {
            return;
        }
        if (!control.checkValidity()) {
            setFieldError(root, control, [control.validationMessage]);
            return;
        }

        clearTimeout(clearState);
        root.dataset.state = 'saving';
        const result = await pending(root, sendAction(form, {}, { optimistic: true }));
        if (result.ok) {
            saved = value;
            setFieldError(root, control, []);
            root.dataset.state = 'saved';
            clearState = setTimeout(() => delete root.dataset.state, 2000);
        } else if (result.errors) {
            root.dataset.state = 'invalid';
            setFieldError(root, control, Object.values(result.errors).flat());
        } else {
            // The server failed: put the last saved value back so the UI never shows unsaved data as saved.
            restoreValue(control, saved);
            delete root.dataset.state;
        }
    };

    const onSubmit = event => {
        event.preventDefault();
        commit();
    };

    root.addEventListener('change', commit);
    form.addEventListener('submit', onSubmit);
    return {
        dispose() {
            root.removeEventListener('change', commit);
            form.removeEventListener('submit', onSubmit);
        },
    };
}
