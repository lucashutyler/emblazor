import { sendAction } from '../core/action.js';

const REMOVE = '[data-k-chip-remove]';

/**
 * KChip: the remove button hides the chip right away. With a server OnRemove the chip's form is posted in the
 * background, and the chip comes back (with an error toast) if that fails.
 */
export function init(chip) {
    const remove = chip.querySelector(REMOVE);
    remove.hidden = false;

    const onClick = async event => {
        event.preventDefault();
        if (chip.hidden) {
            return;
        }
        const form = remove.form;
        const hadFocus = document.activeElement === remove;
        chip.hidden = true;
        if (hadFocus) {
            neighbourButton(chip)?.focus();
        }
        if (!form) {
            chip.remove();
            return;
        }
        const result = await sendAction(form, {}, { optimistic: true });
        if (result.ok) {
            chip.remove();
            return;
        }
        chip.hidden = false;
        if (hadFocus) {
            remove.focus();
        }
    };

    remove.addEventListener('click', onClick);
    return { dispose: () => remove.removeEventListener('click', onClick) };
}

function neighbourButton(chip) {
    const chips = [...chip.parentElement.children].filter(element => element === chip || element.matches('[data-k-chip]:not([hidden])'));
    const index = chips.indexOf(chip);
    return (chips[index + 1] ?? chips[index - 1])?.querySelector(`${REMOVE}:not([hidden])`) ?? null;
}
