import { announcer } from './announce.js';
import { classList, slot, template, topModal } from './dom.js';
import { focusNear } from './focus.js';

const COOKIE = 'emblazor-toasts';
const DURATION = { info: 5000, success: 4000, warning: 7000, error: 9000 };
const armed = new WeakSet();
const REGION = '[data-e-toasts]:not([data-e-toasts-modal])';
let watching = false;

function region() {
    const current = [...document.querySelectorAll(REGION)].pop();
    if (current && !current.hasAttribute('popover')) {
        // The top layer escapes any transformed or clipped ancestor. Applied only with JavaScript, so
        // server-rendered toasts stay visible without it.
        current.setAttribute('popover', 'manual');
    }
    return current;
}

// A modal dialog makes everything outside it inert, so while one is open the toasts live in a copy of the
// region inside it.
function host() {
    const main = region();
    const dialog = main?.showPopover && topModal();
    if (!dialog) {
        return main;
    }
    let local = dialog.querySelector(':scope > [data-e-toasts-modal]');
    if (!local) {
        local = main.cloneNode(false);
        for (const name of ['data-e-strings', 'data-e-static-preview', 'data-e-cookie-path']) {
            local.removeAttribute(name);
        }
        local.setAttribute('data-e-toasts-modal', '');
        dialog.append(local);
    }
    return local;
}

function raise(container) {
    if (!container.showPopover) {
        return;
    }
    // Re-entering the top layer puts toasts above a dialog opened after them.
    if (container.matches(':popover-open')) {
        container.hidePopover();
    }
    container.showPopover();
}

function hideIfEmpty(container) {
    if (container?.hidePopover && !container.querySelector('[data-e-toast]') && container.matches(':popover-open')) {
        container.hidePopover();
    }
}

// Toasts already showing follow the dialog that opens over them, and leave one that closes.
function follow() {
    if (!document.querySelector('[data-e-toasts] [data-e-toast]')) {
        return;
    }
    const target = host();
    if (!target) {
        return;
    }
    const elsewhere = [...document.querySelectorAll('[data-e-toasts]')].filter(container => container !== target);
    const toasts = elsewhere.flatMap(container => [...container.querySelectorAll('[data-e-toast]')]);
    if (toasts.length === 0) {
        return;
    }
    target.append(...toasts);
    elsewhere.forEach(hideIfEmpty);
    raise(target);
}

function watchDialogs() {
    if (watching) {
        return;
    }
    watching = true;
    new MutationObserver(records => {
        if (records.some(record => record.target instanceof HTMLDialogElement)) {
            follow();
        }
    }).observe(document.documentElement, { subtree: true, attributes: true, attributeFilter: ['open'] });
}

export function showToasts(toasts) {
    for (const toast of toasts) {
        showToast(toast);
    }
}

export function showToast({ message, level = 'info', title }) {
    const container = host();
    const toast = template('toast');
    if (!container || !toast) {
        console.warn('Emblazor:', message);
        return;
    }
    toast.dataset.level = level;
    toast.setAttribute('role', level === 'error' ? 'alert' : 'status');
    const levels = JSON.parse(toast.dataset.eLevelClasses || '{}');
    toast.classList.add(...classList(levels[level]));
    const titleSlot = slot(toast, 'title');
    titleSlot.textContent = title ?? '';
    titleSlot.hidden = !title;
    slot(toast, 'message').textContent = message;
    // Shown first: text added to a region that is still hidden can go unannounced.
    raise(container);
    container.append(toast);
    arm(toast);
}

function arm(toast) {
    if (armed.has(toast)) {
        return;
    }
    armed.add(toast);
    let remaining = DURATION[toast.dataset.level] ?? DURATION.info;
    let started = Date.now();
    let timer = setTimeout(dismiss, remaining);

    function dismiss() {
        clearTimeout(timer);
        toast.setAttribute('data-state', 'closing');
        setTimeout(() => {
            const container = toast.parentElement;
            if (toast.contains(document.activeElement)) {
                focusNear(toast);
            }
            toast.remove();
            hideIfEmpty(container);
        }, 150);
    }

    const pause = () => {
        clearTimeout(timer);
        remaining -= Date.now() - started;
    };
    const resume = () => {
        started = Date.now();
        clearTimeout(timer);
        timer = setTimeout(dismiss, Math.max(remaining, 1500));
    };
    toast.addEventListener('pointerenter', pause);
    toast.addEventListener('pointerleave', resume);
    toast.addEventListener('focusin', pause);
    toast.addEventListener('focusout', resume);
    toast.querySelector('[data-e-dismiss]')?.addEventListener('click', dismiss);
}

export function initToasts() {
    watchDialogs();
    announcer();
    const container = region();
    if (!container) {
        return;
    }
    const serverRendered = container.querySelectorAll('[data-e-toast]');
    for (const toast of serverRendered) {
        arm(toast);
    }
    if (serverRendered.length > 0) {
        raise(container);
    }
    consumeCookie(container.dataset.eCookiePath ?? '/', serverRendered.length > 0);
}

function consumeCookie(path, alreadyRendered) {
    const entry = document.cookie.split('; ').find(c => c.startsWith(`${COOKIE}=`));
    if (!entry) {
        return;
    }
    document.cookie = `${COOKIE}=; Max-Age=0; Path=${path}; SameSite=Lax`;
    if (alreadyRendered) {
        return;
    }
    try {
        showToasts(JSON.parse(decodeURIComponent(entry.slice(COOKIE.length + 1))));
    } catch {
        // A malformed cookie carries nothing worth showing.
    }
}
