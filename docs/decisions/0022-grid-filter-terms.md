# 0022: What a column filter term matches

## Context

Loaded rows were filtered by substring of the displayed text. Paged grids parsed the term as an invariant value
and compared for equality, so `1,50` or `01.03.2024` matched nothing in cultures that write them that way, and the
same term gave different rows in the two modes.

## Decision

One definition, applied by the query of a paged grid and by the browser for loaded rows:

| Column | A term matches |
|---|---|
| Text | anywhere in the value, ignoring case |
| Enum, boolean | anywhere in the display name, or in the yes/no text |
| Number | the whole value in the current culture, with or without its currency, percent and group symbols; a value that the column's `C`, `N`, `F` or `P` format rounds to the term matches too |
| Date | the whole date in the current culture or ISO form; without a time it names the whole day |

Loaded rows also match a term that equals the cell's text. A paged grid can't ask a database for that, so it parses
dates with the column's `Format` as well.

Text filtering was rejected for numbers and dates: a database can't search a value as .NET formats it.

There are **no range, date-range or multi-value enum filters.** Each needs its own controls, URL syntax and
public parameters. A consumer who needs one can add it in the `Toolbar` and apply it to `Items` or in an
`ItemsProvider`.

## Consequences

- Filtering loaded rows by part of a number or date no longer works: `20` matches 20, not 1,200.
- Differences remain at the edges. A custom number format (`0.0 'kg'`) matches its text only in loaded rows.
  `TimeOnly`, `TimeSpan` and `Guid` columns match anywhere in loaded rows and one exact value when paged. A
  `DateTimeOffset` term is read in the server's time zone by a paged grid and in the value's own offset for loaded
  rows.
