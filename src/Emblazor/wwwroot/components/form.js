import { pending, sendAction } from '../core/action.js';
import { strings } from '../core/dom.js';
import { setFieldError } from '../core/fields.js';
import { validationText } from '../core/format.js';

export function init(form) {
    // Native validation still runs (checkValidity below); its messages are shown in the themed error slots.
    form.noValidate = true;
    const summary = form.querySelector('[data-e-form-errors]');
    let attempted = false;

    const controls = () => [...form.elements].filter(c => c.name && c.willValidate && !c.matches('[type=hidden]'));

    function showSummary(messages) {
        if (!summary) {
            return;
        }
        const list = summary.querySelector('ul') ?? summary;
        list.replaceChildren(...messages.map(message => Object.assign(document.createElement('li'), { textContent: message })));
        summary.hidden = messages.length === 0;
    }

    function clearErrors() {
        for (const control of controls()) {
            setFieldError(form, control, []);
        }
        showSummary([]);
    }

    function showServerErrors(errors) {
        clearErrors();
        let first = null;
        const unplaced = [];
        for (const [name, messages] of Object.entries(errors)) {
            const control = name ? form.elements.namedItem(name) : null;
            const element = control instanceof RadioNodeList ? control[0] : control;
            if (element) {
                setFieldError(form, element, messages);
                first ??= element;
            } else {
                unplaced.push(...messages);
            }
        }
        showSummary(unplaced);
        (first ?? summary)?.focus?.();
    }

    function validateNatively() {
        let first = null;
        for (const control of controls()) {
            const valid = control.checkValidity();
            setFieldError(form, control, valid ? [] : [validationText(control, strings())]);
            first ??= valid ? null : control;
        }
        first?.focus();
        return first === null;
    }

    const onSubmit = async event => {
        event.preventDefault();
        attempted = true;
        if (form.hasAttribute('data-pending')) {
            return;
        }
        if (!validateNatively()) {
            form.dataset.state = 'invalid';
            return;
        }

        const submitter = event.submitter;
        const extra = submitter?.name ? { [submitter.name]: submitter.value } : {};
        submitter?.setAttribute('data-pending', '');
        let result;
        try {
            result = await pending(form, sendAction(form, extra));
        } finally {
            submitter?.removeAttribute('data-pending');
        }

        if (result.ok) {
            clearErrors();
            form.dataset.state = 'submitted';
            if (form.hasAttribute('data-e-reset-on-success')) {
                form.reset();
                attempted = false;
            }
            form.dispatchEvent(new CustomEvent('k:submitted', { bubbles: true, detail: result }));
        } else if (result.errors) {
            form.dataset.state = 'invalid';
            showServerErrors(result.errors);
        }
    };

    const onEdit = event => {
        const control = event.target;
        if (!attempted || !control.name || !control.willValidate) {
            return;
        }
        setFieldError(form, control, control.checkValidity() ? [] : [validationText(control, strings())]);
    };

    form.addEventListener('submit', onSubmit);
    form.addEventListener('input', onEdit);
    form.addEventListener('change', onEdit);
    return {
        dispose() {
            form.removeEventListener('submit', onSubmit);
            form.removeEventListener('input', onEdit);
            form.removeEventListener('change', onEdit);
        },
    };
}
