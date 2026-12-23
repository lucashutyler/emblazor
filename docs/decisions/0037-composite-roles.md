# 0037. The runtime adds composite widget roles

## Context

`grid`, `tree`, `menu` and `tablist` are promises to assistive technology: arrow keys move inside the widget, Tab moves past it, and screen readers switch out of their reading mode. Only the client runtime keeps that promise. The server rendered the roles anyway, so before the runtime started, or without JavaScript, a screen reader was told of a keyboard model that wasn't there. An editable grid's cells were all `tabindex="-1"`, and tabs that were really links were announced as tabs.

## Decision

The server renders the plain elements: a table, nested lists with `details`, a popover of links and buttons, links that name their panels. The component's module adds the role, together with the ARIA that only means something with it (`aria-selected`, `aria-level`, `aria-expanded`, `aria-readonly`, `aria-multiselectable`, `aria-haspopup`, a panel's `tabindex`), when it starts and again after every morph.

- Modules and themes find elements by `data-` attributes, never by a role the server doesn't send.
- The chosen tab is `aria-current="page"` in the server's HTML, and `data-selected` carries it for themes (ADR 0031).
- Roles that promise no keyboard model (`group`, `separator`, `status`, `alert`, `img`) stay in the server's HTML.

A menu in a browser without popover support is left as it was rendered, which is the same as without JavaScript.

## Consequences

- Tests of server markup assert on `data-` attributes. Tests of roles are browser tests.
- A theme or a script of the consumer's that selected `[role=...]` sees it only once the runtime has started.
