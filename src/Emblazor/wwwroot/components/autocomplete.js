import { actionForm, pending, sendAction } from '../core/action.js';
import { announce } from '../core/announce.js';
import { composing, debounce, setFlag, strings } from '../core/dom.js';
import { setFieldError } from '../core/fields.js';
import { latestWins } from '../core/latest.js';
import { anchor, follow } from '../core/popover.js';

const SEARCH_DELAY = 250;
const PAGE_OPTIONS = 10;

const normalize = text => text.normalize('NFD').replace(/\p{M}/gu, '').toLocaleLowerCase().trim();

/**
 * EAutocomplete: a WAI-ARIA combobox. A static list is filtered in the browser; a server search posts the
 * typed text through the field's search action and renders the JSON options it returns. The chosen value
 * lives in a hidden input under the field's name, which replaces the no-JavaScript select or text input.
 */
export function init(root) {
    const holder = root.querySelector('[data-e-value]');
    const fallback = root.querySelector('[data-e-fallback]');
    const input = root.querySelector('[data-e-combobox]');
    const popup = root.querySelector('[data-e-popup]');
    const listbox = root.querySelector('[data-e-listbox]');
    const status = root.querySelector('[data-e-status]');
    const optionTemplate = root.querySelector('template[data-e-option]');
    const searchTemplate = root.querySelector('template[data-e-search-form]');
    const searchForm = searchTemplate ? document.importNode(searchTemplate.content.querySelector('form'), true) : null;
    const changeForm = actionForm(root);
    const serverMode = root.dataset.eMode === 'server';
    const minLength = Number(root.dataset.eMinLength ?? 1);
    const allowCustom = root.hasAttribute('data-e-allow-custom');
    const fallbackId = fallback.id;
    const queue = latestWins();
    let selected = { value: holder.value, text: input.value };
    let saved = selected;
    let active = null;
    let activeByKey = false;
    let typed = false;
    let searching = null;
    let clearState;

    const options = () => [...listbox.querySelectorAll('[role="option"]')];
    const visibleOptions = () => options().filter(option => !option.hidden);
    const isOpen = () => popup.matches(':popover-open');

    function enhance() {
        holder.disabled = root.hasAttribute('data-disabled');
        fallback.disabled = true;
        fallback.hidden = true;
        fallback.removeAttribute('name');
        input.hidden = false;
        // Not in the server's HTML: a required control that is hidden would stop the form submitting without JavaScript.
        input.required = root.hasAttribute('data-required');
        const label = root.querySelector(`label[for="${CSS.escape(fallbackId)}"]`);
        if (label) {
            label.htmlFor = input.id;
        }
    }

    function showStatus(message, state) {
        status.textContent = message;
        status.hidden = !message;
        if (state) {
            popup.dataset.state = state;
        } else {
            delete popup.dataset.state;
        }
    }

    function markSelected() {
        for (const option of options()) {
            setFlag(option, 'data-selected', selected.value !== '' && option.dataset.value === selected.value);
        }
    }

    function setActive(option, scroll = true) {
        active?.removeAttribute('aria-selected');
        active = option;
        // Only the keyboard scrolls the highlighted option into view; a pointer resting on one hasn't chosen it.
        activeByKey = option !== null && scroll;
        if (!option) {
            input.removeAttribute('aria-activedescendant');
            return;
        }
        option.setAttribute('aria-selected', 'true');
        input.setAttribute('aria-activedescendant', option.id);
        if (scroll) {
            option.scrollIntoView({ block: 'nearest' });
        }
    }

    function move(where) {
        const list = visibleOptions();
        if (list.length === 0) {
            return;
        }
        const index = list.indexOf(active);
        const next = {
            first: list[0],
            last: list.at(-1),
            next: list[index + 1] ?? list[0],
            previous: index <= 0 ? list.at(-1) : list[index - 1],
            pageDown: list[Math.min(index + PAGE_OPTIONS, list.length - 1)],
            pageUp: list[Math.max(index - PAGE_OPTIONS, 0)],
        }[where];
        setActive(next);
    }

    function open() {
        if (input.disabled || isOpen()) {
            return;
        }
        popup.showPopover();
        anchor(popup, input, { matchWidth: true });
        input.setAttribute('aria-expanded', 'true');
    }

    function close() {
        setActive(null);
        if (isOpen()) {
            popup.hidePopover();
        }
        input.setAttribute('aria-expanded', 'false');
    }

    function filter(query) {
        const needle = normalize(query);
        let matches = 0;
        for (const option of options()) {
            option.hidden = needle !== '' && !normalize(option.textContent).includes(needle);
            matches += option.hidden ? 0 : 1;
        }
        if (active?.hidden) {
            setActive(null);
        }
        showStatus(matches === 0 ? strings().noOptions : '', matches === 0 ? 'empty' : null);
        if (typed) {
            announceCount(matches);
        }
    }

    function announceCount(count) {
        const { noOptions, oneResult, resultCount } = strings();
        announce(count === 0 ? noOptions : count === 1 ? oneResult : resultCount.replace('{0}', count), 'results');
    }

    function renderOptions(items) {
        setActive(null);
        listbox.replaceChildren(...items.map((item, index) => {
            const option = optionTemplate.content.firstElementChild.cloneNode(true);
            option.id = `${listbox.id}-r${index}`;
            option.dataset.value = item.value;
            option.textContent = item.text;
            return option;
        }));
        markSelected();
    }

    function cancelSearch() {
        search.cancel();
        searching?.abort();
        searching = null;
        listbox.removeAttribute('aria-busy');
    }

    async function runSearch(query) {
        cancelSearch();
        const controller = new AbortController();
        searching = controller;
        renderOptions([]);
        showStatus(strings().searching, 'searching');
        listbox.setAttribute('aria-busy', 'true');
        open();
        const result = await sendAction(searchForm, { 'e.action': 'search', 'e.query': query }, { quiet: true, signal: controller.signal });
        if (controller.signal.aborted || result.aborted) {
            return;
        }
        searching = null;
        listbox.removeAttribute('aria-busy');
        if (!result.ok) {
            showStatus(result.preview ? result.error : strings().searchFailed, 'error');
            return;
        }
        const items = result.data?.options ?? [];
        renderOptions(items);
        showStatus(items.length === 0 ? strings().noOptions : '', items.length === 0 ? 'empty' : null);
        announceCount(items.length);
    }

    const search = debounce(runSearch, SEARCH_DELAY);

    function openList() {
        if (!serverMode) {
            filter(typed ? input.value : '');
            open();
            return;
        }
        if (options().length > 0) {
            open();
        } else if (input.value.trim().length >= minLength) {
            runSearch(input.value);
        }
    }

    function activateInitial(where) {
        const current = visibleOptions().find(option => option.hasAttribute('data-selected'));
        if (current) {
            setActive(current);
        } else {
            move(where);
        }
    }

    async function save(superseded) {
        const sent = { value: holder.value, text: selected.text };
        if (sent.value === saved.value) {
            if (root.dataset.state === 'invalid' || root.dataset.state === 'saving') {
                setFieldError(root, holder, []);
                delete root.dataset.state;
            }
            return;
        }
        clearTimeout(clearState);
        root.dataset.state = 'saving';
        const result = await pending(root, sendAction(changeForm, {}, { optimistic: true }));
        if (result.ok) {
            saved = sent;
        }
        if (superseded() || holder.value !== sent.value) {
            return;
        }
        if (result.ok) {
            setFieldError(root, holder, []);
            root.dataset.state = 'saved';
            announce(strings().saved);
            clearState = setTimeout(() => delete root.dataset.state, 2000);
        } else if (result.errors) {
            root.dataset.state = 'invalid';
            setFieldError(root, holder, Object.values(result.errors).flat());
        } else {
            // The server failed: show the last saved choice again so the field never claims an unsaved value.
            choose(saved.value, saved.text, { save: false });
            delete root.dataset.state;
        }
    }

    function choose(value, text, { save: shouldSave = true } = {}) {
        input.value = text;
        typed = false;
        if (holder.value === value) {
            selected = { value, text };
            return;
        }
        selected = { value, text };
        holder.value = value;
        markSelected();
        holder.dispatchEvent(new Event('change', { bubbles: true }));
        if (changeForm && shouldSave) {
            queue(save);
        }
    }

    function commit() {
        if (!typed) {
            return;
        }
        const text = input.value.trim();
        if (text === '') {
            choose('', '');
            return;
        }
        const match = options().find(option => normalize(option.textContent) === normalize(text));
        if (match) {
            choose(match.dataset.value, match.textContent);
        } else if (allowCustom) {
            choose(text, text);
        } else {
            input.value = selected.text;
            typed = false;
        }
    }

    const onInput = () => {
        typed = true;
        if (!serverMode) {
            filter(input.value);
            open();
            return;
        }
        if (input.value.trim().length < minLength) {
            cancelSearch();
            renderOptions([]);
            close();
            return;
        }
        search(input.value);
    };

    const onKeyDown = event => {
        if (composing(event)) {
            return;
        }
        switch (event.key) {
            case 'ArrowDown':
            case 'ArrowUp': {
                event.preventDefault();
                const forward = event.key === 'ArrowDown';
                if (!forward && event.altKey && isOpen()) {
                    if (active) {
                        choose(active.dataset.value, active.textContent);
                    }
                    close();
                } else if (!isOpen()) {
                    openList();
                    if (!event.altKey) {
                        activateInitial(forward ? 'first' : 'last');
                    }
                } else {
                    move(forward ? 'next' : 'previous');
                }
                break;
            }
            case 'PageDown':
            case 'PageUp':
                if (isOpen()) {
                    event.preventDefault();
                    move(event.key === 'PageDown' ? 'pageDown' : 'pageUp');
                }
                break;
            case 'Home':
            case 'End':
                if (isOpen() && active) {
                    event.preventDefault();
                    move(event.key === 'Home' ? 'first' : 'last');
                }
                break;
            case 'Enter':
                if (isOpen() && active) {
                    event.preventDefault();
                    choose(active.dataset.value, active.textContent);
                } else {
                    commit();
                }
                close();
                break;
            case 'Escape':
                if (isOpen()) {
                    event.preventDefault();
                    cancelSearch();
                    close();
                } else if (input.value !== '') {
                    event.preventDefault();
                    input.value = '';
                    typed = true;
                }
                break;
            case 'Tab':
                if (isOpen() && activeByKey) {
                    choose(active.dataset.value, active.textContent);
                }
                close();
                break;
        }
    };

    const onBlur = () => {
        cancelSearch();
        commit();
        close();
    };

    const onClick = () => {
        if (!isOpen()) {
            openList();
        }
    };

    const onOptionClick = event => {
        const option = event.target.closest('[role="option"]');
        if (option) {
            choose(option.dataset.value, option.textContent);
            close();
        }
    };

    const onOptionHover = event => {
        const option = event.target.closest('[role="option"]');
        if (option && option !== active) {
            setActive(option, false);
        }
    };

    const keepFocus = event => event.preventDefault();

    const onReset = () => setTimeout(() => {
        selected = { value: holder.value, text: input.value };
        typed = false;
        markSelected();
    });

    // Field errors land on the hidden value input (it carries the name); the combobox is what people see.
    const invalidMirror = new MutationObserver(() => {
        const invalid = holder.getAttribute('aria-invalid');
        if (invalid) {
            input.setAttribute('aria-invalid', invalid);
        } else {
            input.removeAttribute('aria-invalid');
        }
    });

    const focusCombobox = () => input.focus();

    enhance();
    const unfollow = follow(popup, input, { matchWidth: true });
    const form = holder.form;
    input.addEventListener('input', onInput);
    input.addEventListener('keydown', onKeyDown);
    input.addEventListener('blur', onBlur);
    input.addEventListener('click', onClick);
    popup.addEventListener('mousedown', keepFocus);
    listbox.addEventListener('click', onOptionClick);
    listbox.addEventListener('pointermove', onOptionHover);
    holder.addEventListener('focus', focusCombobox);
    form?.addEventListener('reset', onReset);
    invalidMirror.observe(holder, { attributes: true, attributeFilter: ['aria-invalid'] });

    return {
        update() {
            enhance();
            selected = { value: holder.value, text: input.value };
            saved = selected;
            typed = false;
        },
        dispose() {
            cancelSearch();
            clearTimeout(clearState);
            unfollow();
            invalidMirror.disconnect();
            input.removeEventListener('input', onInput);
            input.removeEventListener('keydown', onKeyDown);
            input.removeEventListener('blur', onBlur);
            input.removeEventListener('click', onClick);
            popup.removeEventListener('mousedown', keepFocus);
            listbox.removeEventListener('click', onOptionClick);
            listbox.removeEventListener('pointermove', onOptionHover);
            holder.removeEventListener('focus', focusCombobox);
            form?.removeEventListener('reset', onReset);
        },
    };
}
