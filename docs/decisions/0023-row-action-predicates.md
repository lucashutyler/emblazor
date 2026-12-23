# 0023: Row actions can be hidden or disabled per row

## Context

`ERowAction` had no per-row predicate. The server must refuse an action for a row that doesn't offer it, but an
action request never enumerates `Items` or calls a provider (invariant 5), so it has no row to ask the predicate
about.

## Decision

- `ERowAction` takes `IsVisible` and `IsDisabled` predicates over the item. It is now `ERowAction<TItem>`; markup
  inside a grid infers the type, so only code that names the type changes.
- When any action of a name has a predicate, each enabled button carries the row's key protected with ASP.NET
  Core Data Protection, for that grid, action and signed-in user. The server takes the key from that ticket and
  refuses the action without one. Nothing is stored on the server.
- An inline edit of a grid with such actions re-renders the row, so buttons follow the new values.

## Consequences

- A forged or borrowed key can't run an action the page never offered.
- The answer is the one given when the row was rendered. A consumer whose rows change while a page is open checks
  again in `OnRowAction` and calls `Fail`.
- Servers that share traffic need shared Data Protection keys, as antiforgery already does.
