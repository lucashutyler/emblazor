# 0043: Confirmation, server search and grid filters without JavaScript

## Context

`Confirm` was skipped without JavaScript, including when the script failed to load, so a destructive action ran at
once. A server-search autocomplete fell back to a text input that posted the typed text as the value, which is useless
for a keyed value. A grid's filter form had only a visually hidden submit button.

## Decision

**Confirm: ask on the page.** The runtime asks before it posts. A plain post of an `EButton`, `EMenuItem` or
`ERowAction` with `Confirm` means nothing has asked, so the handler doesn't run. The component renders the question
with a Confirm button, which posts the same fields plus `e.confirmed`, and a Cancel link. The question travels in the
request and response only; the server keeps nothing. It isn't a security check: a crafted post can include
`e.confirmed`, as it could skip the dialog before.

Declined: refusing the action without JavaScript (it has to still work), and a popover in the page's HTML (a second
copy of every confirmed control, per grid row, and new theme slots).

Not covered: `Confirm` on an `EButton` with no `OnClick`, such as a form's submit button. It asks only with
JavaScript, because Emblazor doesn't run the handler that receives that post.

**Server search: the full text of one option.** The plain input shows the option's text. On a plain post the server
runs `OnSearch` with what was typed and accepts it when exactly one result has that text, ignoring case, or when it's
the current value's text. Otherwise the field says to type a full name. A handler that caps its results should rank an
exact match first. With `AllowCustomValue` the typed text stays the value.

**Grid filter: a visible button.** Without JavaScript the form has an Apply button (in `<noscript>`). When a script
fails to load, `<noscript>` doesn't apply and Enter in a filter still submits; showing the button until the runtime
hides it would shift every grid on every load.

**Required autocomplete.** The combobox the runtime reveals is `required` only once it's revealed. A hidden required
control stops a form from submitting at all.

## Consequences

A new component with `Confirm` has to hold its plain posts the same way (`HoldForConfirmation`).
