/** Which addresses a document may hold. The server's DocumentUrl follows the same rules. */
export function isLink(url) {
    return isAllowed(url, ['http', 'https', 'mailto', 'tel']);
}

export function isImage(url) {
    return isAllowed(url, ['http', 'https']);
}

function isAllowed(url, schemes) {
    if (typeof url !== 'string' || url.length === 0 || url.length > 2000 || /[\s\u0000-\u001f\u007f-\u009f]/.test(url)) {
        return false;
    }
    const scheme = /^([^/?#:]*):/.exec(url);
    return !scheme || schemes.includes(scheme[1].toLowerCase());
}

/** What someone typed as an address, completed the way a browser's address bar would, or null when it can't be one. */
export function toLink(typed) {
    const url = typed.trim();
    if (/^[^\s@/:]+@[^\s@/]+\.[^\s@/]+$/.test(url)) {
        return `mailto:${url}`;
    }
    const complete = /^[\w-]+(\.[\w-]+)+([/?#:].*)?$/.test(url) ? `https://${url}` : url;
    return isLink(complete) ? complete : null;
}
