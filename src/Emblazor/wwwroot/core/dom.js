export function template(name) {
    const source = [...document.querySelectorAll(`template[data-e-template="${name}"]`)].pop();
    return source ? source.content.firstElementChild.cloneNode(true) : null;
}

let cachedStrings;

export function strings() {
    if (!cachedStrings || !cachedStrings.source?.isConnected) {
        const source = [...document.querySelectorAll('[data-e-strings]')].pop();
        cachedStrings = { source, values: source ? JSON.parse(source.dataset.eStrings) : {} };
    }
    return {
        networkError: "The server couldn't be reached.",
        serverError: 'Something went wrong on the server.',
        confirm: 'Confirm',
        cancel: 'Cancel',
        dismiss: 'Dismiss',
        yes: 'Yes',
        no: 'No',
        searching: 'Searching…',
        noOptions: 'No matches',
        searchFailed: "The search couldn't be completed.",
        loadError: "The data couldn't be loaded.",
        fileTooLarge: '{0} is larger than {1}.',
        tooManyFiles: 'Too many files. The limit is {0}.',
        fileTypeNotAllowed: "{0} isn't an accepted file type.",
        removeFile: 'Remove {0}',
        saved: 'Saved',
        oneResult: '1 result',
        resultCount: '{0} results',
        uploaded: 'Upload complete',
        rowRemoved: 'Row removed',
        itemsLoaded: '{0} items loaded',
        staticPreviewNotSaved: "This is a static preview with no server, so changes aren't saved. They last until you reload the page.",
        staticPreviewNeedsServer: "This needs a server, and this static preview doesn't have one.",
        ...cachedStrings.values,
    };
}

export function slot(root, name) {
    return root.querySelector(`[data-e-slot="${name}"]`);
}

export function classList(value) {
    return (value ?? '').split(/\s+/).filter(Boolean);
}

/**
 * The modal dialog on top, if any. Everything outside it is inert, so whatever must be clickable or announced
 * has to be inside it. The browser doesn't say which of several is on top; the one holding focus is.
 */
export function topModal() {
    const modals = [...document.querySelectorAll('dialog[open]')].filter(dialog => dialog.matches(':modal'));
    return modals.findLast(dialog => dialog.contains(document.activeElement)) ?? modals.at(-1) ?? null;
}

/** Whether a key belongs to an input method composing text. Safari reports the Enter that ends one only as 229. */
export function composing(event) {
    return event.isComposing || event.keyCode === 229;
}

export function setFlag(element, name, on) {
    if (on) {
        element.setAttribute(name, '');
    } else {
        element.removeAttribute(name);
    }
}

export function listen(target, type, handler, options) {
    target.addEventListener(type, handler, options);
    return () => target.removeEventListener(type, handler, options);
}

export function debounce(fn, wait) {
    let timer;
    const debounced = (...args) => {
        clearTimeout(timer);
        timer = setTimeout(() => fn(...args), wait);
    };
    debounced.cancel = () => clearTimeout(timer);
    return debounced;
}

export function uid(prefix = 'k') {
    uid.counter = (uid.counter ?? 0) + 1;
    return `${prefix}-c${uid.counter}`;
}
