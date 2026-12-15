# 0007: EGrid works in client mode or server mode, decided by its parameters

## Context

Sorting and filtering should be client-only when the data is already in the page (CLAUDE.md's cheapest layer),
but large tables must page on the server so a database returns one page.

## Decision

- **Client mode:** `Items` without `PageSize`. Every row is rendered once. Sorting and filtering run in the
  browser; rows that don't match are hidden with `hidden`. The sort and filters are written to the query string
  with `history.replaceState`, so a reload or shared link restores them, and the server applies the same query on
  render (which also makes it work without JavaScript).
- **Server mode:** `PageSize` set, or `ItemsProvider`. Sort, filter and page are query-string parameters, applied
  to the `IQueryable` (sort and filter expressions are translated so EF Core sends filter values as parameters) or
  passed to the provider. Sort and page links are ordinary links, and the filters are a GET form. With JavaScript,
  a change fetches just the grid for the new URL, filters after a short pause in typing (see 0011).
- Query keys are `sort` (`Name` or `-Name`), `page` and `q.{Column}`, prefixed with `{Name}.` when the grid has a
  `Name`, so several grids on one page keep separate state.

## Consequences

- The same markup and URLs work with and without JavaScript in both modes.
- Client mode suits up to a few hundred rows; the docs point larger sets to server mode.
