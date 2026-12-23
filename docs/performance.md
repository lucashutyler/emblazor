# Performance budgets for the document tools

`ESpreadsheet`, `EDocumentEditor` and `EPresentation` have to stay quick at these sizes:

| Tool | Size measured |
|---|---|
| Spreadsheet | 1,000,000 rows of 6 columns in a store that reads by range, and 5,000 rows with a formula in each |
| Document | 5,000 blocks |
| Presentation | 200 slides |

`tests/Emblazor.BrowserTests/PerformanceTests.cs` measures every row below against the sample app in a real browser.

| What | Budget | Measured |
|---|---:|---:|
| Until it can be used: sheet, document, deck | 1,000 ms | 41, 192, 156 ms |
| Key to paint: sheet, document, deck | 50 ms | 1, 8, 4 ms |
| 95th percentile frame, scrolling a million rows | 25 ms | 9 ms |
| 95th percentile frame, dragging on a slide | 25 ms | 8 ms |
| Reads during a fast scroll | 0 | 0 |
| Jumping somewhere in a million rows until it shows | 500 ms | 325 ms |
| First calculation of 5,000 formulas | 200 ms | 31 ms |
| An edit that 5,000 formulas depend on | 100 ms | 7 ms |
| Pasting 10,000 cells | 500 ms | 33 ms |
| Parsing a CSV file of 100,000 rows | 1,000 ms | 31 ms |
| Choosing a 20 MB CSV file until its first rows show | 1,000 ms | 53 ms |
| Slowest save or heartbeat: sheet, document, deck | 250 ms | 24, 10, 52 ms |
| Cells that exist as elements | 1,000 | 171 |
| Slides drawn of 200 | 30 | 14 |
| Memory for scripts and data: sheet, document, deck | 20 MB | 2, 3, 2 MB |
| Scripts, uncompressed: sheet, document, deck | 330, 205, 280 KB | 325, 202, 276 KB |

Measured in December 2026 on an Apple silicon Mac, with the server on the same machine, so there is no network in
these times. The script budgets were set from the first measurement, to catch growth; the others were chosen first.
150 ms of a jump is the pause before rows are asked for. The sheet's and document's were raised
when the toolbars and menus gained their keyboard behavior.

## What fails a build

- **Counts and sizes** (reads, elements, slides, memory, script size) have to be within budget.
- **Times** have to be within four times the budget, since shared machines are slow and uneven. That catches work that
  has become disproportionate, not a slowdown of a tenth. `EMBLAZOR_BUDGET_FACTOR=1` holds them to the budget itself.

`EMBLAZOR_PERFORMANCE_LOG` names a file that gets one JSON line per measurement. CI attaches it to each run and lists
it in the run's summary, so two commits can be compared.

```bash
EMBLAZOR_BUDGET_FACTOR=1 EMBLAZOR_PERFORMANCE_LOG=performance.jsonl dotnet test --project tests/Emblazor.BrowserTests -- --filter-class "*PerformanceTests"
```

## Not measured

A store over a real database, a network between the browser and the server, and many people on one document at once.
The first page of a 5,000-block document is about 850 KB of HTML and of a 200-slide deck about 1.4 MB before
compression, because both are readable without JavaScript.
