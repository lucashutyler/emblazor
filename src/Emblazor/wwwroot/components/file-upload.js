import { actionForm, pending, sendAction } from '../core/action.js';
import { announce } from '../core/announce.js';
import { slot, strings } from '../core/dom.js';
import { setFieldError } from '../core/fields.js';
import { fill, localeOrDefault, validationText } from '../core/format.js';

function formatSize(bytes) {
    const { sizeUnits: units, culture } = strings();
    let size = bytes;
    let unit = 0;
    while (size >= 1024 && unit < units.length - 1) {
        size /= 1024;
        unit++;
    }
    const number = new Intl.NumberFormat(localeOrDefault(culture), { maximumFractionDigits: unit === 0 ? 0 : 1, useGrouping: false }).format(size);
    return fill(units[unit], culture, number);
}

function format(template, ...values) {
    return template.replace(/\{(\d+)\}/g, (match, index) => String(values[index] ?? match));
}

function accepts(accept, file) {
    const tokens = accept.split(',').map(token => token.trim().toLowerCase()).filter(Boolean);
    if (tokens.length === 0) {
        return true;
    }
    const name = file.name.toLowerCase();
    const type = file.type.toLowerCase();
    return tokens.some(token => {
        if (token.startsWith('.')) {
            return name.endsWith(token);
        }
        if (token.endsWith('/*')) {
            return type.startsWith(token.slice(0, -1));
        }
        return type === token;
    });
}

const fileKey = file => `${file.name}:${file.size}:${file.lastModified}`;

/**
 * EFileUpload: a drop zone over the native file input, the chosen files listed with sizes and remove buttons,
 * and the field's limits checked before anything is posted. Inside a form the input's files post with it;
 * standalone, files upload as soon as they're chosen, with a progress bar.
 */
export function init(root) {
    const input = root.querySelector('input[type="file"]');
    const zone = root.querySelector('[data-e-dropzone]');
    const prompt = root.querySelector('[data-e-prompt]');
    const list = root.querySelector('[data-e-files]');
    const itemTemplate = root.querySelector('template[data-e-file-item]');
    const progress = root.querySelector('[data-e-progress]');
    const uploadForm = actionForm(root);
    const maxSize = Number(root.dataset.eMaxSize) || Infinity;
    const maxFiles = Number(root.dataset.eMaxFiles) || Infinity;
    let chosen = [...input.files];
    let clearState;

    function render(files, state) {
        list.replaceChildren(...files.map(file => {
            const item = itemTemplate.content.firstElementChild.cloneNode(true);
            slot(item, 'name').textContent = file.name;
            slot(item, 'size').textContent = formatSize(file.size);
            const remove = item.querySelector('[data-e-remove]');
            remove.setAttribute('aria-label', format(strings().removeFile, file.name));
            // An upload that already happened can't be taken back from here.
            remove.hidden = uploadForm !== null;
            if (state) {
                item.dataset.state = state;
            }
            return item;
        }));
        list.hidden = files.length === 0;
    }

    function enhance() {
        zone.setAttribute('data-e-enhanced', '');
        prompt.hidden = false;
        render(chosen);
    }

    function setFiles(files) {
        chosen = files;
        const transfer = new DataTransfer();
        for (const file of files) {
            transfer.items.add(file);
        }
        input.files = transfer.files;
        render(files);
    }

    function showErrors(errors) {
        if (errors.length > 0) {
            setFieldError(root, input, errors);
        } else if (root.hasAttribute('data-invalid')) {
            setFieldError(root, input, input.checkValidity() ? [] : [validationText(input, strings())]);
        }
    }

    function check(files) {
        const accepted = [];
        const errors = [];
        for (const file of files) {
            if (!accepts(input.accept, file)) {
                errors.push(format(strings().fileTypeNotAllowed, file.name));
            } else if (file.size > maxSize) {
                errors.push(format(strings().fileTooLarge, file.name, formatSize(maxSize)));
            } else {
                accepted.push(file);
            }
        }
        return { accepted, errors };
    }

    function take(files) {
        const { accepted, errors } = check(files);
        let next;
        if (!input.multiple) {
            next = accepted.slice(0, 1);
        } else if (uploadForm) {
            next = accepted;
        } else {
            const known = new Set(chosen.map(fileKey));
            next = [...chosen, ...accepted.filter(file => !known.has(fileKey(file)))];
        }
        if (next.length > maxFiles) {
            errors.push(format(strings().tooManyFiles, maxFiles));
            next = next.slice(0, maxFiles);
        }
        if (uploadForm && next.length === 0) {
            input.value = '';
            showErrors(errors);
            return;
        }
        const added = next.filter(file => !chosen.includes(file));
        setFiles(next);
        showErrors(errors);
        if (!uploadForm && added.length) {
            announce(format(strings().fileAdded, added.map(file => file.name).join(', ')));
        }
        if (uploadForm) {
            upload(next);
        }
    }

    async function upload(files) {
        clearTimeout(clearState);
        root.dataset.state = 'uploading';
        render(files, 'uploading');
        progress.value = 0;
        progress.hidden = false;
        const result = await pending(root, sendAction(uploadForm, {}, { optimistic: true, onProgress: fraction => { progress.value = fraction; } }));
        progress.hidden = true;
        input.value = '';
        chosen = [];
        render(files, result.ok ? 'uploaded' : 'failed');
        if (result.ok) {
            setFieldError(root, input, []);
            root.dataset.state = 'uploaded';
            announce(strings().uploaded);
            clearState = setTimeout(() => delete root.dataset.state, 2000);
        } else if (result.errors) {
            root.dataset.state = 'invalid';
            setFieldError(root, input, Object.values(result.errors).flat());
        } else {
            delete root.dataset.state;
        }
    }

    // The input's own events are handled here; the files it ends up with may differ from what was picked.
    const onChange = event => {
        event.stopPropagation();
        take([...input.files]);
    };

    const onInput = event => event.stopPropagation();

    const onDragOver = event => {
        if (input.disabled || !event.dataTransfer?.types.includes('Files')) {
            return;
        }
        event.preventDefault();
        event.dataTransfer.dropEffect = 'copy';
        zone.dataset.state = 'dragover';
    };

    const onDragLeave = event => {
        if (!zone.contains(event.relatedTarget)) {
            delete zone.dataset.state;
        }
    };

    const onDrop = event => {
        event.preventDefault();
        delete zone.dataset.state;
        if (!input.disabled) {
            take([...event.dataTransfer.files]);
        }
    };

    const onRemove = event => {
        const button = event.target.closest('[data-e-remove]');
        if (!button) {
            return;
        }
        const index = [...list.children].indexOf(button.closest('[data-e-file]'));
        const removed = chosen[index];
        setFiles(chosen.filter((_, i) => i !== index));
        showErrors([]);
        announce(format(strings().fileRemoved, removed.name));
        input.focus();
    };

    const onReset = () => setTimeout(() => {
        chosen = [];
        render([]);
    });

    enhance();
    const form = input.form;
    input.addEventListener('change', onChange);
    input.addEventListener('input', onInput);
    zone.addEventListener('dragenter', onDragOver);
    zone.addEventListener('dragover', onDragOver);
    zone.addEventListener('dragleave', onDragLeave);
    zone.addEventListener('drop', onDrop);
    list.addEventListener('click', onRemove);
    form?.addEventListener('reset', onReset);

    return {
        update() {
            chosen = [...input.files];
            enhance();
        },
        dispose() {
            clearTimeout(clearState);
            input.removeEventListener('change', onChange);
            input.removeEventListener('input', onInput);
            zone.removeEventListener('dragenter', onDragOver);
            zone.removeEventListener('dragover', onDragOver);
            zone.removeEventListener('dragleave', onDragLeave);
            zone.removeEventListener('drop', onDrop);
            list.removeEventListener('click', onRemove);
            form?.removeEventListener('reset', onReset);
        },
    };
}
