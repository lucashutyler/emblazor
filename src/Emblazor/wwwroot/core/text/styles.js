/** The declarations of each class in a pasted page's own style sheets. Excel, Numbers and Keynote keep formats there. */
export function classStyles(page) {
    const styles = new Map();
    for (const [, name, body] of [...page.querySelectorAll('style')].map(style => style.textContent).join('\n').matchAll(/\.([\w-]+)\s*\{([^}]*)\}/g)) {
        styles.set(name, `${styles.get(name) ?? ''};${body}`);
    }
    return styles;
}

/** An element's declarations by property, its classes' first, lowercased. */
export function styleOf(element, styles) {
    const declared = {};
    for (const part of [...[...element.classList].map(name => styles.get(name) ?? ''), element.getAttribute('style') ?? ''].join(';').split(';')) {
        const at = part.indexOf(':');
        if (at > 0) {
            declared[part.slice(0, at).trim().toLowerCase()] = part.slice(at + 1).trim().toLowerCase();
        }
    }
    return declared;
}
