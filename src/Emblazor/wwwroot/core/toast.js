import { classList, slot, template } from './dom.js';

const COOKIE = 'emblazor-toasts';
const DURATION = { info: 5000, success: 4000, warning: 7000, error: 9000 };
const armed = new WeakSet();

function region() {
    const regions = [...document.querySelectorAll('[data-e-toasts]')].filter(r => r.isConnected);
    const current = regions.pop();
    if (current && !current.hasAttribute('popover')) {
        // The top layer escapes any transformed or clipped ancestor. Applied only with JavaScript, so
        // server-rendered toasts stay visible without it.
        current.setAttribute('popover', 'manual');
    }
    return current;
}

function raise(container) {
    if (!container.matches(':popover-open')) {
        container.showPopover?.();
        return;
    }
    // Re-entering the top layer puts toasts above a dialog opened after them.
    container.hidePopover();
    container.showPopover();
}

export function showToasts(toasts) {
    for (const toast of toasts) {
        showToast(toast);
    }
}

export function showToast({ message, level = 'info', title }) {
    const container = region();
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
    container.append(toast);
    raise(container);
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
        const container = toast.parentElement;
        setTimeout(() => {
            toast.remove();
            if (container && !container.querySelector('[data-e-toast]') && container.matches(':popover-open')) {
                container.hidePopover();
            }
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
