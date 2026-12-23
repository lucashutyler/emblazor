import { actionForm, pending, sendAction } from '../core/action.js';
import { announce } from '../core/announce.js';
import { strings } from '../core/dom.js';
import { validationText } from '../core/format.js';
import { controlValue, restoreValue, setFieldError } from '../core/fields.js';
import { latestWins } from '../core/latest.js';

/** A standalone field with OnChange: saves its value as soon as it changes. */
export function init(root) {
    const form = actionForm(root);
    const control = root.querySelector('input:not([type=hidden]), textarea, select');
    if (!form || !control) {
        return;
    }
    const queue = latestWins();
    let saved = controlValue(control);
    let clearState;

    async function save(superseded) {
        const value = controlValue(control);
        if (value === saved) {
            if (root.dataset.state === 'invalid' || root.dataset.state === 'saving') {
                setFieldError(root, control, []);
                delete root.dataset.state;
            }
            return;
        }
        if (!control.checkValidity()) {
            setFieldError(root, control, [validationText(control, strings())]);
            return;
        }

        clearTimeout(clearState);
        root.dataset.state = 'saving';
        const result = await pending(root, sendAction(form, {}, { optimistic: true }));
        if (result.ok) {
            saved = value;
        }
        // Typed into or changed again since: that value is the one that counts, and is saved in its turn.
        if (superseded()) {
            return;
        }
        if (controlValue(control) !== value) {
            delete root.dataset.state;
            return;
        }
        if (result.ok) {
            setFieldError(root, control, []);
            root.dataset.state = 'saved';
            announce(strings().saved);
            clearState = setTimeout(() => delete root.dataset.state, 2000);
        } else if (result.errors) {
            root.dataset.state = 'invalid';
            setFieldError(root, control, Object.values(result.errors).flat());
        } else {
            // The server failed: put the last saved value back so the UI never shows unsaved data as saved.
            restoreValue(control, saved);
            delete root.dataset.state;
        }
    }

    const commit = () => queue(save);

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
