import { setFlag } from './dom.js';

/** The element that shows a field's error message: `[data-e-error-for="name"]` within the scope. */
export function errorSlot(scope, name) {
    return name ? scope.querySelector(`[data-e-error-for="${CSS.escape(name)}"]`) : null;
}

/** Shows (or, with no messages, clears) a field's error: message text, aria-invalid and data-invalid. */
export function setFieldError(scope, control, messages) {
    const name = control.name || control.dataset.eField;
    const slot = errorSlot(scope, name);
    const invalid = messages.length > 0;
    for (const element of controlsNamed(scope, control)) {
        if (invalid) {
            element.setAttribute('aria-invalid', 'true');
        } else {
            element.removeAttribute('aria-invalid');
        }
    }
    const root = control.closest('[data-e-field]');
    if (root) {
        setFlag(root, 'data-invalid', invalid);
    }
    if (slot) {
        slot.textContent = messages.join(' ');
        slot.hidden = !invalid;
    }
}

function controlsNamed(scope, control) {
    if (!control.name || !(control.form ?? scope).elements) {
        return [control];
    }
    const item = (control.form ?? scope).elements.namedItem(control.name);
    return item instanceof RadioNodeList ? [...item] : [control];
}

export function controlValue(control) {
    if (control.type === 'checkbox') {
        return control.checked;
    }
    if (control.type === 'radio') {
        return radioGroup(control).find(radio => radio.checked)?.value ?? '';
    }
    if (control instanceof HTMLSelectElement && control.multiple) {
        return [...control.selectedOptions].map(o => o.value).join('\u0000');
    }
    return control.value;
}

export function restoreValue(control, value) {
    if (control.type === 'checkbox') {
        control.checked = value;
    } else if (control.type === 'radio') {
        for (const radio of radioGroup(control)) {
            radio.checked = radio.value === value;
        }
    } else if (control instanceof HTMLSelectElement && control.multiple) {
        const values = new Set(String(value).split('\u0000'));
        for (const option of control.options) {
            option.selected = values.has(option.value);
        }
    } else {
        control.value = value;
    }
}

function radioGroup(radio) {
    const group = radio.form?.elements.namedItem(radio.name);
    return group instanceof RadioNodeList ? [...group].filter(r => r.type === 'radio') : [radio];
}
