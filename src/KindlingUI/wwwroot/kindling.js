import { initToasts } from './core/toast.js';
import { installCommandPolyfill } from './core/commands.js';

// The module can be evaluated twice when the inline <script> and the JS initializer resolve to different
// URLs (fingerprinted vs. plain), so all state lives on one shared runtime object.
const runtime = (globalThis.__kindling ??= createRuntime(new URL('./', import.meta.url)));

export const start = runtime.start;
export const attachBlazor = runtime.attachBlazor;
export const scan = runtime.scan;

if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => runtime.start(), { once: true });
} else {
    runtime.start();
}

function createRuntime(baseUrl) {
    const controllers = new WeakMap();
    const live = new Set();
    const modules = new Map();
    const pending = new Set();
    let started = false;
    let blazorAttached = false;

    function load(type) {
        if (!/^[a-z][a-z0-9-]*$/.test(type)) {
            return Promise.reject(new Error(`KindlingUI: unknown component type "${type}".`));
        }
        let module = modules.get(type);
        if (!module) {
            module = import(new URL(`components/${type}.js`, baseUrl).href);
            modules.set(type, module);
        }
        return module;
    }

    function initElement(element) {
        if (controllers.has(element)) {
            return;
        }
        controllers.set(element, null);
        const work = initialize(element);
        pending.add(work);
        work.finally(() => pending.delete(work));
    }

    async function initialize(element) {
        try {
            const module = await load(element.dataset.k);
            if (!element.isConnected) {
                controllers.delete(element);
                return;
            }
            controllers.set(element, module.init(element) ?? {});
            live.add(element);
        } catch (error) {
            controllers.delete(element);
            console.error(`KindlingUI: couldn't initialize a "${element.dataset.k}" component.`, error);
        }
    }

    function scan(root = document) {
        if (root instanceof Element && root.matches('[data-k]')) {
            initElement(root);
        }
        for (const element of root.querySelectorAll('[data-k]')) {
            initElement(element);
        }
    }

    function sweep() {
        for (const element of live) {
            if (!element.isConnected) {
                controllers.get(element)?.dispose?.();
                controllers.delete(element);
                live.delete(element);
            }
        }
    }

    function refresh() {
        for (const element of live) {
            controllers.get(element)?.update?.();
        }
    }

    /** After a region is morphed into `root`: components it removed stop, kept ones update and new ones start. */
    function settle(root) {
        sweep();
        for (const element of live) {
            if (root.contains(element)) {
                controllers.get(element)?.update?.();
            }
        }
        scan(root);
    }

    function adoptStylesheets() {
        // Enhanced navigation may move or drop the inline <link>s as it diffs the body. A copy in <head>
        // keeps the styles applied while that happens, so components never flash unstyled.
        for (const link of document.querySelectorAll('body link[data-k-asset]')) {
            const href = link.getAttribute('href');
            if (![...document.head.querySelectorAll('link[data-k-head-asset]')].some(l => l.getAttribute('href') === href)) {
                const copy = document.createElement('link');
                copy.rel = 'stylesheet';
                copy.href = href;
                copy.dataset.kHeadAsset = link.dataset.kAsset;
                document.head.append(copy);
            }
        }
    }

    function onEnhancedLoad() {
        sweep();
        refresh();
        scan();
        adoptStylesheets();
        initToasts();
    }

    function start() {
        if (started) {
            return;
        }
        started = true;
        installCommandPolyfill();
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
