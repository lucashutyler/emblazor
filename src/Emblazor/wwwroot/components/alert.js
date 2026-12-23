import { focusNear } from '../core/focus.js';

/** EAlert: reveals the dismiss button, which removes the alert from the page. */
export function init(alert) {
    const dismiss = alert.querySelector('[data-e-dismiss]');
    if (!dismiss) {
        return {};
    }
    dismiss.hidden = false;
    const onClick = () => {
        if (alert.contains(document.activeElement)) {
            focusNear(alert);
        }
        alert.remove();
    };
    dismiss.addEventListener('click', onClick);
    return { dispose: () => dismiss.removeEventListener('click', onClick) };
}
