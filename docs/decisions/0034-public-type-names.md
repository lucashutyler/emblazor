# 0034: Names of public types that aren't components

## Context

The root namespace held pairs of identical enums (`AlertLevel` and `ToastLevel`, `ButtonSize` and `SpinnerSize`,
`GridSelectionMode` and `TreeSelectionMode`), a `GridSelection<TItem>` that never used `TItem`, and generic names
such as `SortDirection` that collide with QuickGrid's as soon as a file imports both.

## Decision

- One enum per idea: `EMessageLevel`, `ESize` and `ESelectionMode`.
- A public type whose name is a general noun, and could as well come from another library, takes the `E` prefix
  that components and the grid's provider types already have: `EMessageLevel`, `ESize`, `ESelectionMode`,
  `ESortDirection`, `EOrientation`, `EChartType`.
- A type whose name already says which component it belongs to (`ButtonVariant`, `TooltipPlacement`,
  `ColumnAlign`, `RowUpdate`) keeps it.
- `GridSelection` is not generic, like `TreeSelection`.

## Consequences

- A test fails when a public type takes the name of one of QuickGrid's.
- `EmblazorToasts.Show` and `EAlert.Level` take the same enum.
