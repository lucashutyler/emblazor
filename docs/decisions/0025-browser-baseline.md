# 0025. A stated browser baseline, and HTML for what a browser can't enhance

## Context

The runtime relies on the Popover API, `<dialog>`, invoker commands and `<details name>`. Nothing said which browsers
that leaves out, and in one without the Popover API some components threw from their event handlers.

## Decision

The baseline is Chrome and Edge 114, Firefox 125 and Safari 17.4. The runtime checks for the one feature it can't
work around, the Popover API, and doesn't start the components that rest on it (menu, tooltip, autocomplete and the
three editors). Their server-rendered HTML is what people get. Everything else is enhanced as usual.

Invoker commands keep their small polyfill. `<details name>` degrades by itself.

We don't gate the whole runtime: most components need nothing new, and several of them offer their server save only as
a `<noscript>` button, which a browser with JavaScript never shows.

## Consequences

A component that starts to need a newer feature joins the list in `emblazor.js`, or raises the baseline with a new
record.
