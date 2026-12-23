# 0033: Which QuickGrid names the grid uses

## Context

The grid matched QuickGrid's `Items`, `ItemsProvider` and `Sortable`, and named other things its own way:
`Key` for `ItemKey`, `Header` for `Title`, `Field` for `Property`, `PageSize` for `Pagination` and `InitialSort`
for `InitialSortDirection`. Nothing is released, so renaming is still free.

## Decision

Take QuickGrid's name where the parameter means the same thing:

| Was | Is |
|-----|----|
| `EGrid.Key`, `ETreeView.Key` | `ItemKey` |
| `Header` on `EColumn` and `ETemplateColumn` | `Title` |
| `EColumn.Field` | `Property` |

The tree has no QuickGrid equivalent, but a row's and a node's identity should be asked for the same way.

Keep two names, because QuickGrid's would promise something else:

- **`PageSize`, not `Pagination`.** QuickGrid's `Pagination` takes a `PaginationState` object that a component
  holds and mutates between renders. A static page holds nothing between requests; the page number is in the URL
  and the only thing the consumer chooses is the size.
- **`InitialSort`, not `InitialSortDirection`.** In QuickGrid that parameter only sets the direction, and a second
  one, `IsDefaultSortColumn`, picks the column. `InitialSort` does both, so it keeps a name of its own rather than
  behaving differently under QuickGrid's.

## Consequences

- Markup carried over from QuickGrid works for the column and key names. Paging and default sort need a change.
- `RowUpdate.Key` and `RowAction.Key` keep their names: they hold one row's key, not the way to get it.
