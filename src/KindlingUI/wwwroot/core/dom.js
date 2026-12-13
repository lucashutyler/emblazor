export function template(name) {
    const source = [...document.querySelectorAll(`template[data-k-template="${name}"]`)].pop();
    return source ? source.content.firstElementChild.cloneNode(true) : null;
}

let cachedStrings;

export function strings() {
    if (!cachedStrings || !cachedStrings.source?.isConnected) {
        const source = [...document.querySelectorAll('[data-k-strings]')].pop();
        cachedStrings = { source, values: source ? JSON.parse(source.dataset.kStrings) : {} };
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
        staticPreviewNotSaved: "This is a static preview with no server, so changes aren't saved. They last until you reload the page.",
        staticPreviewNeedsServer: "This needs a server, and this static preview doesn't have one.",
        ...cachedStrings.values,
    };
}

export function slot(root, name) {
    return root.querySelector(`[data-k-slot="${name}"]`);
}

export function classList(value) {
    return (value ?? '').split(/\s+/).filter(Boolean);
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
