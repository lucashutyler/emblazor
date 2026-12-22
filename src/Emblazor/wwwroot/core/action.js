import { strings } from './dom.js';
import { morph, parseElement } from './morph.js';
import { showToast, showToasts } from './toast.js';

export const ACTION_HEADER = 'Emblazor-Action';
export const REGION_HEADER = 'Emblazor-Region';

let previewNoticeShown = false;

export function actionForm(root) {
    const id = root.dataset.eActionForm;
    return id ? document.getElementById(id) : null;
}

/**
 * Posts a component's hidden action form to the current page and returns the parsed action result.
 * Toasts and redirects in the result are applied here; validation errors are left to the component.
 * Unless `quiet`, failures without field errors are reported with an error toast. `onProgress` receives
 * the uploaded fraction (0 to 1) of the request body. `optimistic` marks an action whose change the page already
 * shows, so a static preview, which has no server to send it to, can treat it as saved.
 *
 * `timeout` fails the action after that many milliseconds without an answer or upload progress. `keepalive` lets it
 * outlive the page, for small bodies. `followRedirect: false` leaves a redirect in the result for the caller, and
 * `recoverToken` fetches a fresh antiforgery token and tries once more when the server refused the old one. `url` is the
 * page to post to when that may no longer be the one in the address bar.
 */
export async function sendAction(form, fields = {}, options = {}) {
    if (isStaticPreview()) {
        return previewResult(options.optimistic ?? false, options.quiet ?? false);
    }
    const result = await post(form, fields, options);
    if (result.code === 'antiforgery' && options.recoverToken && await refreshToken(form, options.url)) {
        return post(form, fields, options);
    }
    return result;
}

async function post(form, fields, { quiet = false, signal, files, onProgress, timeout, keepalive = false, followRedirect = true, recoverToken = false, url = form.getAttribute('action') || location.href }) {

    const body = new FormData(form);
    for (const [name, value] of Object.entries(fields)) {
        if (value === undefined || value === null) {
            continue;
        }
        body.delete(name);
        for (const item of Array.isArray(value) ? value : [value]) {
            body.append(name, item);
        }
    }
    for (const [name, file] of files ?? []) {
        body.append(name, file);
    }

    const deadline = timeout ? startDeadline(timeout, signal) : null;
    const effectiveSignal = deadline?.signal ?? signal;
    let response;
    try {
        response = onProgress || (timeout && !keepalive)
            ? await postWithProgress(url, body, effectiveSignal, fraction => {
                deadline?.extend();
                onProgress?.(fraction);
            })
            : await fetch(url, {
                method: 'POST',
                body,
                signal: effectiveSignal,
                keepalive,
                credentials: 'same-origin',
                headers: { [ACTION_HEADER]: '1', Accept: 'application/json' },
            });
    } catch (error) {
        if (error?.name === 'AbortError' && !deadline?.expired) {
            return { ok: false, aborted: true };
        }
        return fail(strings().networkError, 0, quiet);
    } finally {
        deadline?.stop();
    }

    let result = null;
    try {
        result = await response.json();
    } catch {
        result = null;
    }
    if (!result || typeof result !== 'object') {
        return fail(strings().serverError, response.status, quiet);
    }

    result.status = response.status;
    if (result.toasts?.length) {
        showToasts(result.toasts);
    }
    const willRetry = recoverToken && result.code === 'antiforgery';
    if (!result.ok && !result.errors && !result.redirect && !quiet && !willRetry) {
        showToast({ message: result.error || strings().serverError, level: 'error' });
    }
    if (result.redirect && followRedirect) {
        navigate(result.redirect);
    }
    return result;
}

function startDeadline(timeout, signal) {
    const controller = new AbortController();
    const abort = () => controller.abort();
    let timer;
    const deadline = {
        signal: controller.signal,
        expired: false,
        extend() {
            clearTimeout(timer);
            timer = setTimeout(() => {
                deadline.expired = true;
                controller.abort();
            }, timeout);
        },
        stop() {
            clearTimeout(timer);
            signal?.removeEventListener('abort', abort);
        },
    };
    if (signal?.aborted) {
        abort();
    }
    signal?.addEventListener('abort', abort, { once: true });
    deadline.extend();
    return deadline;
}

const TOKEN = 'input[name="__RequestVerificationToken"]';

async function refreshToken(form, url = form.getAttribute('action') || location.href) {
    const current = form.querySelector(TOKEN);
    if (!current || !form.id) {
        return false;
    }
    try {
        const response = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'text/html' }, signal: AbortSignal.timeout(10000) });
        const page = new DOMParser().parseFromString(await response.text(), 'text/html');
        const fresh = page.getElementById(form.id)?.querySelector(TOKEN);
        if (!response.ok || !fresh) {
            return false;
        }
        current.value = fresh.value;
        return true;
    } catch {
        return false;
    }
}

/**
 * Asks the server for the rendering of `elements` (components, by their data-e-id) at `url`, with the same GET a
 * link to `url` would make, and morphs each into place, so URL state such as a paged grid's sort changes without
 * loading the page. Failures show a toast and leave the components as they were.
 */
export async function fetchRegions(elements, url, { signal } = {}) {
    if (isStaticPreview()) {
        return previewResult(false, false);
    }

    let result = null;
    try {
        const response = await fetch(url, {
            signal,
            credentials: 'same-origin',
            headers: { [REGION_HEADER]: elements.map(element => element.dataset.eId).join(' '), Accept: 'application/json' },
        });
        result = await response.json();
        result.status = response.status;
    } catch (error) {
        if (error?.name === 'AbortError') {
            return { ok: false, aborted: true };
        }
    }

    if (result?.redirect) {
        navigate(result.redirect);
        return result;
    }
    if (!result?.ok || elements.some(element => typeof result.regions?.[element.dataset.eId] !== 'string')) {
        return fail(strings().loadError, result?.status ?? 0, false);
    }
    for (const element of elements) {
        const updated = morph(element, parseElement(result.regions[element.dataset.eId]));
        globalThis.__emblazor?.settle(updated);
    }
    return result;
}

function isStaticPreview() {
    return document.querySelector('[data-e-static-preview]') !== null;
}

// fetch can't report upload progress, so requests that need it go through XMLHttpRequest.
function postWithProgress(url, body, signal, onProgress) {
    return new Promise((resolve, reject) => {
        if (signal?.aborted) {
            reject(new DOMException('The request was aborted.', 'AbortError'));
            return;
        }
        const xhr = new XMLHttpRequest();
        const abort = () => xhr.abort();
        xhr.open('POST', url);
        xhr.setRequestHeader(ACTION_HEADER, '1');
        xhr.setRequestHeader('Accept', 'application/json');
        xhr.upload.addEventListener('progress', event => {
            if (event.lengthComputable) {
                onProgress(event.loaded / event.total);
            }
        });
        xhr.upload.addEventListener('load', () => onProgress(1));
        xhr.addEventListener('load', () => {
            signal?.removeEventListener('abort', abort);
            resolve(new Response(xhr.response, { status: xhr.status }));
        });
        xhr.addEventListener('error', () => reject(new TypeError('The request failed.')));
        xhr.addEventListener('abort', () => reject(new DOMException('The request was aborted.', 'AbortError')));
        signal?.addEventListener('abort', abort, { once: true });
        xhr.send(body);
    });
}

function previewResult(optimistic, quiet) {
    if (!optimistic) {
        if (!quiet) {
            showToast({ message: strings().staticPreviewNeedsServer, level: 'warning' });
        }
        return { ok: false, error: strings().staticPreviewNeedsServer, status: 0, preview: true };
    }
    if (!previewNoticeShown) {
        previewNoticeShown = true;
        showToast({ message: strings().staticPreviewNotSaved, level: 'info' });
    }
    return { ok: true, status: 0, preview: true };
}

function fail(message, status, quiet) {
    if (!quiet) {
        showToast({ message, level: 'error' });
    }
    return { ok: false, error: message, status, failed: true };
}

export function navigate(url) {
    const target = new URL(url, location.href);
    // The target comes from a consumer's redirect, which may echo a return URL; `javascript:` would run as script.
    if (target.protocol !== 'http:' && target.protocol !== 'https:') {
        console.warn(`Emblazor: refused to follow a redirect to a "${target.protocol}" URL.`);
        return;
    }
    if (target.origin === location.origin && globalThis.Blazor?.navigateTo) {
        globalThis.Blazor.navigateTo(target.href);
    } else {
        location.assign(target.href);
    }
}

/** Marks an element busy for the duration of a promise. */
export async function pending(element, promise) {
    element.setAttribute('data-pending', '');
    element.setAttribute('aria-busy', 'true');
    try {
        return await promise;
    } finally {
        element.removeAttribute('data-pending');
        element.removeAttribute('aria-busy');
    }
}
