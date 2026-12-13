/**
 * Updates `target` in place to match `source`, keeping element identity (and so focus, scroll position and
 * attached listeners) wherever the structure allows. Children are matched by id or data-k-key first,
 * then by position and tag name.
 */
export function morph(target, source) {
    if (target.nodeType !== source.nodeType || target.nodeName !== source.nodeName) {
        target.replaceWith(source);
        return source;
    }
    if (target.nodeType === Node.TEXT_NODE || target.nodeType === Node.COMMENT_NODE) {
        if (target.nodeValue !== source.nodeValue) {
            target.nodeValue = source.nodeValue;
        }
        return target;
    }
    syncAttributes(target, source);
    syncFormState(target, source);
    syncChildren(target, source);
    return target;
}

/** Parses an HTML string (table rows included) into its first element. */
export function parseElement(html) {
    const holder = document.createElement('template');
    holder.innerHTML = html.trim();
    return holder.content.firstElementChild;
}

function keyOf(node) {
    return node.nodeType === Node.ELEMENT_NODE ? (node.id || node.getAttribute('data-k-key') || null) : null;
}

function syncAttributes(target, source) {
    for (const { name } of [...target.attributes]) {
        if (!source.hasAttribute(name)) {
            target.removeAttribute(name);
        }
    }
    for (const { name, value } of source.attributes) {
        if (target.getAttribute(name) !== value) {
            target.setAttribute(name, value);
        }
    }
}

function syncFormState(target, source) {
    if (target instanceof HTMLInputElement) {
        if (target.type === 'checkbox' || target.type === 'radio') {
            target.checked = source.hasAttribute('checked');
        } else if (target !== document.activeElement) {
            target.value = source.getAttribute('value') ?? '';
        }
    } else if (target instanceof HTMLTextAreaElement && target !== document.activeElement) {
        target.value = source.textContent;
    } else if (target instanceof HTMLOptionElement) {
        target.selected = source.hasAttribute('selected');
    }
}

function syncChildren(target, source) {
    const keyed = new Map();
    for (const child of target.childNodes) {
        const key = keyOf(child);
        if (key) {
            keyed.set(key, child);
        }
    }

    let cursor = target.firstChild;
    for (const incoming of [...source.childNodes]) {
        const key = keyOf(incoming);
        let match = key ? keyed.get(key) : null;
        if (match) {
            keyed.delete(key);
        } else if (!key && cursor && !keyOf(cursor) && cursor.nodeType === incoming.nodeType && cursor.nodeName === incoming.nodeName) {
            match = cursor;
        }

        if (!match) {
            target.insertBefore(incoming, cursor);
            continue;
        }
        if (match === cursor) {
            cursor = cursor.nextSibling;
        } else {
            target.insertBefore(match, cursor);
        }
        morph(match, incoming);
    }

    while (cursor) {
        const next = cursor.nextSibling;
        cursor.remove();
        cursor = next;
    }
}
