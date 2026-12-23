import { initToasts } from './core/toast.js';
import { installCommandPolyfill } from './core/commands.js';
import { explainQueryLink } from './core/preview.js';

// The module can be evaluated twice when the inline <script> and the JS initializer resolve to different
// URLs (fingerprinted vs. plain), so all state lives on one shared runtime object.
const runtime = (globalThis.__emblazor ??= createRuntime(new URL('./', import.meta.url)));

export const start = runtime.start;
export const attachBlazor = runtime.attachBlazor;
export const scan = runtime.scan;

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => runtime.start(), { once: true });
} else {
    runtime.start();
}

function createRuntime(baseUrl) {
    // Components whose enhancement rests on the Popover API: without it they're left as the HTML the server sent.
    const needsPopover = new Set(['menu', 'tooltip', 'autocomplete', 'spreadsheet', 'document-editor', 'presentation']);
    const hasPopover = typeof HTMLElement.prototype.showPopover === 'function';
    const controllers = new WeakMap();
    const identities = new WeakMap();
    const live = new Set();
    const modules = new Map();
    const pending = new Set();
    let started = false;
    let blazorAttached = false;

    function load(type) {
        if (!/^[a-z][a-z0-9-]*$/.test(type)) {
            return Promise.reject(new Error(`Emblazor: unknown component type "${type}".`));
        }
        let module = modules.get(type);
        if (!module) {
            module = import(new URL(`components/${type}.js`, baseUrl).href);
            modules.set(type, module);
        }
        return module;
    }

    function initElement(element) {
        if (controllers.has(element) || (!hasPopover && needsPopover.has(element.dataset.e))) {
            return;
        }
        controllers.set(element, null);
        const work = initialize(element);
        pending.add(work);
        work.finally(() => pending.delete(work));
    }

    async function initialize(element) {
        try {
            const module = await load(element.dataset.e);
            if (!element.isConnected) {
                controllers.delete(element);
                return;
            }
            attach(element, module);
        } catch (error) {
            controllers.delete(element);
            console.error(`Emblazor: couldn't initialize a "${element.dataset.e}" component.`, error);
        }
    }

    function attach(element, module) {
        controllers.set(element, module.init(element) ?? {});
        identities.set(element, identityOf(element));
        live.add(element);
    }

    function detach(element) {
        controllers.get(element)?.dispose?.();
        controllers.delete(element);
        live.delete(element);
    }

    // A controller can hold on to what it was started for, so an element that now stands for something else
    // (enhanced navigation and morphing reuse elements) has to start over.
    function identityOf(element) {
        return `${element.dataset.e}|${element.dataset.eId}|${location.pathname}`;
    }

    /**
     * Brings a component that stayed on the page in line with markup the server rendered again. The new markup
     * has lost what the runtime added, so a component either puts that back in `update()` or is started afresh.
     */
    function reapply(element) {
        const controller = controllers.get(element);
        const identity = identities.get(element);
        const changed = identity !== identityOf(element);
        if (identity.startsWith(`${element.dataset.e}|`)) {
            controller.update?.();
        }
        if (controller.update && !changed) {
            return;
        }
        detach(element);
        if (element.dataset.e !== undefined) {
            initElement(element);
        }
    }

    function scan(root = document) {
        if (root instanceof Element && root.matches('[data-e]')) {
            initElement(root);
        }
        for (const element of root.querySelectorAll('[data-e]')) {
            initElement(element);
        }
    }

    function sweep() {
        for (const element of live) {
            if (!element.isConnected) {
                detach(element);
            }
        }
    }

    /** After a region is morphed into `root`: components it removed stop, kept ones update and new ones start. */
    function settle(root) {
        sweep();
        for (const element of [...live]) {
            if (root.contains(element)) {
                reapply(element);
            }
        }
        scan(root);
    }

    function adoptStylesheets() {
        // Enhanced navigation may move or drop the inline <link>s as it diffs the body. A copy in <head>
        // keeps the styles applied while that happens, so components never flash unstyled.
        for (const link of document.querySelectorAll('body link[data-e-asset]')) {
            const href = link.getAttribute('href');
            if (![...document.head.querySelectorAll('link[data-e-head-asset]')].some(l => l.getAttribute('href') === href)) {
                const copy = document.createElement('link');
                copy.rel = 'stylesheet';
                copy.href = href;
                copy.dataset.eHeadAsset = link.dataset.eAsset;
                document.head.append(copy);
            }
        }
    }

    function onEnhancedLoad() {
        adoptStylesheets();
        settle(document.documentElement);
        initToasts();
    }

    function start() {
        if (started) {
            return;
        }
        started = true;
        installCommandPolyfill();
        document.addEventListener('click', explainQueryLink);
        adoptStylesheets();
        initToasts();
        scan();
        if (globalThis.Blazor?.addEventListener) {
            attachBlazor(globalThis.Blazor);
        }
    }

    function attachBlazor(blazor) {
        start();
        if (blazorAttached || !blazor?.addEventListener) {
            return;
        }
        blazorAttached = true;
        blazor.addEventListener('enhancedload', onEnhancedLoad);
    }

    /** Resolves once every component found so far has finished initializing. */
    async function ready() {
        while (pending.size > 0) {
            await Promise.all(pending);
        }
    }

    return { start, attachBlazor, scan, settle, ready };
}
