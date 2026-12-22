# 0024: Export and selection cover every page of a paged grid

## Context

A paged grid holds one page, so the browser's CSV export wrote only that page and selection reported only its
keys. Covering the rest needs the server, and invariant 4 says the page is the endpoint.

## Decision

- The runtime sends a region query (0011) with the extra header `Emblazor-All-Rows: <grid id>`. The grid renders
  every row of the URL's filters and sort instead of one page, and nothing on the page changes. It answers only
  when it is `Exportable` or selects multiple rows.
- The browser writes the CSV from that rendering with the code that exports loaded rows, so column order, hidden
  columns and the protection against spreadsheet formulas stay in one place.
- The selection lives in the browser while paging. Before the first change of a grid with `OnSelectionChanged`,
  the runtime reads all rows, unfiltered, so preselected rows on unopened pages stay selected. The header checkbox
  selects every row the filters leave. Keys are posted as one JSON field.
- At most 10,000 rows are handed over; above that the person is asked to filter first. An `ItemsProvider` is asked
  for one more than that, and must return every row when the total is within it.

A server-written CSV was rejected: it needs a second export path, and a response type the page doesn't have.

## Consequences

- Export and the first selection change cost one query for all matching rows.
- Without JavaScript, **Save selection** still posts only the current page's choices. A handler that must not lose
  selections made elsewhere has to merge in that case.
- Selection is forgotten when the page is left, like other client state.
