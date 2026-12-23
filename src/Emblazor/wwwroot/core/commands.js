let installed = false;

/**
 * Invoker commands (`commandfor` / `command`) open dialogs and popovers without JavaScript in current
 * browsers. This fills the gap in older ones, including custom `--commands` dispatched as `command` events.
 */
export function installCommandPolyfill() {
    if (installed || 'command' in HTMLButtonElement.prototype) {
        return;
    }
    installed = true;
    document.addEventListener('click', event => {
        const button = event.target.closest?.('button[commandfor]');
        if (!button || button.disabled) {
            return;
        }
        const target = document.getElementById(button.getAttribute('commandfor'));
        if (!target) {
            return;
        }
        const command = button.getAttribute('command') ?? '';
        switch (command) {
            case 'show-modal':
                if (!target.open) {
                    target.showModal();
                }
                break;
            case 'close':
                target.close(button.value);
                break;
            case 'request-close':
                if (target.requestClose) {
                    target.requestClose(button.value);
                } else {
                    target.close(button.value);
                }
                break;
            case 'toggle-popover':
                target.togglePopover?.();
                break;
            case 'show-popover':
                target.showPopover?.();
                break;
            case 'hide-popover':
                target.hidePopover?.();
                break;
            default:
                if (command.startsWith('--')) {
                    target.dispatchEvent(Object.assign(new Event('command', { cancelable: true }), { command, source: button }));
                }
        }
    });
}
