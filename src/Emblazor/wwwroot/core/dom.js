export function template(name) {
    const source = [...document.querySelectorAll(`template[data-e-template="${name}"]`)].pop();
    return source ? source.content.firstElementChild.cloneNode(true) : null;
}

let cachedStrings;

export function strings() {
    const source = [...document.querySelectorAll('[data-e-strings]')].pop();
    const json = source?.dataset.eStrings;
    // Enhanced navigation can keep the element and change what it says, such as to another language.
    if (!cachedStrings || cachedStrings.json !== json) {
        cachedStrings = { json, values: json ? JSON.parse(json) : {} };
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
        fileAdded: '{0} added',
        fileRemoved: '{0} removed',
        saved: 'Saved',
        oneResult: '1 result',
        resultCount: '{0} results',
        uploaded: 'Upload complete',
        rowRemoved: 'Row removed',
        itemsLoaded: '{0} items loaded',
        oneItemLoaded: '1 item loaded',
        sizeUnits: ['{0} B', '{0} KB', '{0} MB', '{0} GB', '{0} TB'],
        required: 'Required',
        invalidValue: 'Enter a valid value.',
        minimumValue: 'Enter {0} or more.',
        maximumValue: 'Enter {0} or less.',
        stepValue: 'Enter a value in steps of {0}.',
        earliestValue: 'Enter {0} or later.',
        latestValue: 'Enter {0} or earlier.',
        tooShort: 'Enter at least {0} characters.',
        tooLong: 'Enter no more than {0} characters.',
        culture: '',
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

/**
 * Copy, cut and paste within `root`. They're listened for on the document because Firefox sends them to the body, not to
 * the focused element, when nothing there is selected; `target` is where the person is either way.
 */
export function onClipboard(root, type, handler, signal) {
    document.addEventListener(type, event => {
        const target = event.target === document.body ? document.activeElement : event.target;
        if (root.contains(target)) {
            handler(event, target);
        }
    }, { signal });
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
