# 0016: A server action in a grid or tree template fails at render time, for now

## Context

A POST has to find the form it was sent to among the components the request renders. An action request deliberately
renders no grid rows and no tree nodes, so that it never enumerates `Items` or calls a provider. A button or switch in
a template column therefore posted to a form that wasn't there.

Supporting it means the request would have to load the one item the action is about and render its template before
dispatching. The grid can only find an item by key by querying `Items`, has no way to at all with an `ItemsProvider`,
and Blazor chooses the handler while the page renders.

## Decision

Don't support it yet. A component with a server handler (or an `EForm`) declared inside content an action request
doesn't render (`EGrid` columns, toolbar, empty and error content; `ETreeView` item templates) throws an
`InvalidOperationException` when the page renders, naming the component and what to do instead. It fails on the first
page load, not on the first click.

Without a handler the same components are fine there, since they post nothing.

## Consequences

- Per-row actions in a grid go through `ERowAction` and `OnRowAction`. Per-row toggles can use an editable column.
- A plain post without JavaScript would have worked, because it renders the rows; it's refused with the rest, so that
  a page doesn't depend on whether the runtime started.
- Trees have no per-node action yet.
- Supporting it later needs a way for a component to be given one item by key, and a new ADR.
