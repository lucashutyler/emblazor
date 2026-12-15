# 0012: How the spreadsheet, document editor and presentation fit the invariants and the package

## Context

Issue 108 adds three editors for document-style work. They are far larger than any existing component, and CLAUDE.md's
invariants were written for forms and grids. Issue 109 lists the points where the invariants don't plainly say what to
do. This record answers each one so that the spreadsheet (issue 113) can start. A sheet has to scale to millions of
rows, and several people may edit one document. The save and sync protocol is in 0013; numeric budgets are issue
111's, and every number here is provisional until it sets them.

## Decision

**Names.** The components are `ESpreadsheet`, `EDocumentEditor` and `EPresentation`. `EDocEditor` is dropped: no other
component abbreviates, and `EDocument` would be confused with the three tools' documents. Their models are `Workbook`,
`TextDocument` and `Deck` (`SpreadsheetDocument` is the Open XML SDK's name for something else). Each component takes
a `DocumentId`, a `DocumentProvider` and `OnSave`, and optionally an `EditorName` to show other people (0013). The
provider is a delegate, not a value, so that a save request never opens the document just to render the page.

**One package.** The tools ship inside `Emblazor`. The runtime imports `components/{type}.js` relative to its own
URL and only on pages that use that type (`load` in `emblazor.js`), so the cost is package size, not page weight. A
second package would need a module registry across packages and could drift from the protocol's version.

**Storage.** `TextDocument` and `Deck` are loaded and stored whole. A sheet can't be, so `ESpreadsheet` reads and
writes through `IWorkbookStore`: read a range of rows by position, read and write rows by id, insert and delete rows
in order, a few aggregates, and the document's header, change log and check-outs (0013), with one change set written
in one transaction. `Workbook` implements it in memory over one serialized value, which is all a small sheet needs. A
large sheet needs the consumer's own implementation over their database; the package ships none, because it has no
dependency beyond the framework, and the sample carries a reference one. `DocumentProvider` returns the store. Issue
113 fixes the members.

**Stable ids.** Rows, columns, sheets, blocks, slides and elements have ids the browser generates, and everything is
addressed by them: other people insert and delete rows, so `B2` isn't a stable name. Formulas store references by row
and column id and are shown as `A1` text from current positions; a range read returns the position of each row a
formula in it refers to. A row exists once it has an id. Below the last row the browser shows a bounded margin of
blank rows, and typing there creates the rows down to that point.

**How a sheet reaches the browser.** By range. The page embeds the sheet list, the row counts, the columns and the
first range, overscan included. After that the browser asks for more with a `range` action on the component's form
(0013), which calls the store with a position and a count, as `EGrid`'s `ItemsProvider` is called with a page.

**Overscan.** A read asks for well more than is visible: provisionally 100 rows when 30 show, and at least three times
the visible rows on a taller screen, within the range cap. At rest the extra rows are split above and below; after a
scroll most of them go in the direction of travel. The buffer is refilled, not waited for: once scrolling slows or
pauses (provisionally 150 ms), a read goes out if fewer than one screen of loaded rows is left on either side, and it
asks only for rows that aren't cached. So ordinary scrolling stays inside loaded rows, and placeholder rows appear
only when someone outruns the buffer or jumps. Nothing is requested during a fast scroll, and a read whose rows are no
longer near the view is cancelled. Overscan is about loaded data; far fewer rows than that exist as elements.

What has been seen is cached by row id, least recently seen dropped first (provisionally 100,000 rows), never rows
with unsaved edits. The scroll position maps linearly to a row index on a scaled track, since browsers cap an
element's height, and the view is anchored on a row id, so rows inserted above by someone else don't move it. A region
query (0011) was rejected for range reads: it renders every other data component and returns HTML. Embedded data is
text that Razor encodes inside an inert element; a JSON `<script>` would need raw markup, which the security rules
forbid for consumer data.

A document or a deck is embedded when small (provisionally under 256 KB) and otherwise fetched whole with a `load`
action. Loading them by range would need its own ADR.

**Formulas.** The browser evaluates; the server has no formula engine. A formula is calculated by a browser that has
it in view, from the cells it refers to, which are fetched and cached like viewed ranges, up to 100,000 cells for one
formula (provisional). `SUM`, `COUNT`, `MIN`, `MAX` and `AVERAGE` over a larger range are answered by the store, and
only when no cell in the range is a formula; the browser asks again when a sync reports a change to that sheet.
Anything else over a larger range is an error value, not a wrong number. A formula cell stores its last result,
written by the browser with the edit that changed it. That result is shown, marked as pending, until the browser has
calculated its own, and it is what the table without JavaScript shows. Nobody keeps every stored result current: a
formula far from any edit is recalculated when someone views it. Two engines kept identical, or a server engine with a
dependency graph in the consumer's database, were rejected for now. Issue 114 builds an engine that can wait for
cells, whose dependency graph covers only what is loaded.

**HTML first, and what works without JavaScript.** Each tool renders a read-only view:

- `ESpreadsheet`: a `<table>` of one range of one sheet (provisionally 100 rows by 26 columns), with row and column
  headers, the row count and a note that formula results are as last calculated. Sheet tabs and the next and previous
  range are ordinary links, using 0007's query keys, answered by the same range read.
- `EDocumentEditor`: the document as semantic HTML.
- `EPresentation`: one `<section>` per slide, in reading order, printable.

Without JavaScript the tools don't edit, import or export. Download and upload as a no-JS editing path was rejected: a
download needs a file response the page can't give, which means a library endpoint. In a static preview (0010) nothing
answers a range read, so the sheet is embedded whole up to 256 KB (provisional), and rows past what is embedded say
they need a server.

**Zero client-side dependencies.** Everything in the browser is our own plain ES modules. No vendored parser and no
WebAssembly. Module workers (`new Worker(url, { type: 'module' })`) are part of the plain-module runtime: they load
our own files from `_content/Emblazor/`, resolved from `import.meta.url` like component modules, so a `worker-src
'self'` policy allows them. No blob or inline workers, no shared workers and no service worker (it would need a script
at the consumer's site root). There is no main-thread fallback: every browser we support has module workers.

**Spreadsheet files.** CSV and the native format, read in the browser in a worker. XLSX and XLS are dropped until
further notice; opening one says to save it as CSV. An import becomes a new sheet, sent as ordinary change sets
(0013), so it never replaces existing content.

**"Live" means autosave and sync.** Edits are saved over action POSTs, and a heartbeat on the same form brings back
what other people changed (0013). Several people can edit one document. A cell, block or element is checked out while
someone is editing it, the last save wins otherwise, and each person sees the others' edits and check-outs within
seconds, not as they type. There is no cursor sharing, list of who is present, or merging of text. The server keeps no
document session; what makes this work is stored with the document. Showing edits as they are typed needs server push,
which means a library-owned endpoint and a connection per tab. That is left to a later ADR; a sync response is already
what such a channel would carry.

**DOM, not canvas, for all three.** `ESpreadsheet` is a virtualized DOM grid: only visible rows and cells exist as
elements, and they are reused while scrolling. `EDocumentEditor` edits real DOM through the platform's editing
support, with our model as the source of truth. `EPresentation` positions DOM elements, with SVG for shapes, and draws
only the thumbnails in view. So every part takes slot classes from the theme, state stays in `data-` attributes, and
in-cell editing, IME composition (issue 38), selection and assistive technology use what the platform provides. The
spreadsheet is a `role="grid"` with `aria-rowcount`, `aria-colcount` and row and column indexes, focus on a real cell,
and a live region for announcements. Slot names reuse `EGrid`'s where the concept is the same and follow issue 48's
vocabulary when it lands. A canvas layer needs a new ADR, measurements from issue 111 showing that the DOM can't meet
a budget, and an answer for theme tokens and a parallel accessible tree.

## Consequences

- Invariant 5 bends for reads. `range`, `load` and the heartbeat call the tool's own store during an action request,
  as `EAutocomplete`'s search does, and their responses are data, not a compact result. A range is bounded
  (provisionally 20,000 cells); other data components still skip their queries, and saves stay small.
- Invariant 3 holds to the letter and stretches in spirit: a large sheet needs a store written by the consumer. It is
  storage code, like an `ItemsProvider`, not an endpoint, middleware or JavaScript, but it is much more of it.
- Invariant 6 is met by a partial view: without JavaScript a sheet is read a range at a time, and nothing is editable.
- A read deep into a million rows costs what the store's position lookup costs. Issue 111 has to measure it.
- A formula over a large range that contains formulas doesn't calculate, and stored results can be out of date until
  viewed. Both are visible to the user, as an error value and a pending mark.
- The native formats and every operation exist twice, in JavaScript and in C#, because the server validates and
  applies what the browser sends (0013). Shared fixtures keep them the same.
- The package grows by the three tools' modules and models. Pages that don't use them download none of it.
- Issue 115 loses XLSX and XLS, and issue 114's question of where computed values live is answered: with the document,
  as a fallback, not as the truth.

## As built

What building the three tools settled or changed:

- **The budgets** are in `docs/performance.md`. The DOM meets them all, so there is no case for a canvas.
- **The spreadsheet's range index.** Finding the formulas that depend on a cell by looking at every range took over two
  seconds for 5,000 formulas. Ranges are filed by column and by stretches of rows instead.
- **Blank rows.** The margin below the last row starts at 1,000 rows and grows as the view comes near its end, up to
  100,000, which is as far down as typing can create rows in one go. A sheet scrolls until its last row is at the
  bottom of the view and no further. Columns do the same to the right, from 50 blank ones up to the 1,000 that a sheet
  can have: writing, formatting or resizing there makes the columns up to that one. Rows on their way are drawn as empty cells with a wipe across them.
- **The reference store** in the sample, `LedgerStore`, is in memory. One over SQLite was dropped because its native
  package has a known high-severity vulnerability and the build refuses it.
- **Slides** are 960 by 540 units, laid out at that size and scaled, so lines break in the same places on the stage, in
  the list, in the show and on paper. A table on a slide is a text element that holds a table block.
- **Files.** A deck is exported as `*.slides.json`, and opening one adds its slides after the current one. A document is
  exported as Markdown, and opens Markdown, HTML and plain text.
- **The clipboard** between the tools, and from other programs, is `text/html` and `text/plain` read through an
  allow-list. `tests/Emblazor.BrowserTests/Fixtures` holds payloads with what each has to become. They are written for
  this repository after what those programs produce, not captured from them.
