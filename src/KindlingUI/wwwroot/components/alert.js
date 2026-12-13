/** KAlert: reveals the dismiss button, which removes the alert from the page. */
export function init(alert) {
    const dismiss = alert.querySelector('[data-k-dismiss]');
    if (!dismiss) {
        return {};
    }
    dismiss.hidden = false;
    const onClick = () => alert.remove();
    dismiss.addEventListener('click', onClick);
    return { dispose: () => dismiss.removeEventListener('click', onClick) };
}
