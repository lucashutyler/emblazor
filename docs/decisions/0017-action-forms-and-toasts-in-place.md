# 0017: Action forms and the toast region render in place, in ways that survive their surroundings

## Context

A component renders its hidden action form where it is, and the first component on a page also renders the assets and
the toast region there. HTML parsing is unforgiving about both: forms can't nest, and a `<form>` or `<div>` ends an open
`<p>`. An action button inside a form left the outer form cut in two, and a badge at the start of a paragraph lost the
rest of its sentence.

Moving them elsewhere isn't open to us. A consumer would have to place an outlet in their layout, which is plumbing;
rewriting the response to move markup to the end of `<body>` would mean buffering pages and fighting streaming
rendering; and inside a `<template>` a form does nothing without JavaScript.

## Decision

- **Inside an `EForm`,** the action forms of the components in it render after it, through `ActionFormOutlet`.
  Buttons point at them with the `form` attribute.
- **Each action form is held in an `<object hidden>`.** With no `data` or `type` an object is only its content, and the
  parser doesn't end a paragraph for a `<form>` inside one. The autocomplete's search form is in a `<template>` already
  and needs none.
- **The toast region and toasts are built from `<span>`s,** with `display` set by CSS. The stylesheet, script and
  templates are already allowed in a paragraph.

## Consequences

- A component with a phrasing root (badge, chip, button) can be used in running text, with or without a server handler.
  Components whose own root is a block, such as a field or a grid, still can't.
- A hand-written `<form>` or Blazor's `EditForm` around an action component is still not supported: the component can't
  see it, so it can't move its form out. Use `EForm`, or put the component outside the form.
- CSS or tests that reach an action form as a direct sibling of its component need to allow for the `<object>` around
  it. The form's `id` is unchanged.
