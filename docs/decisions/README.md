# Architecture decision records

Short records of design decisions that CLAUDE.md and the README don't settle on their own. Each one has the
context, the decision and its consequences. Add a new file (`NNNN-short-title.md`) rather than rewriting an old
one; if a decision is reversed, mark the old record superseded and link the new one.

| # | Decision |
|---|----------|
| [0001](0001-target-frameworks.md) | Target .NET 10 (LTS) and add .NET 11 when the SDK supports it |
| [0002](0002-action-protocol.md) | The action protocol between the runtime and the page |
| [0003](0003-non-generic-eform.md) | EForm is not generic; generic components need an explicit type with method-group handlers |
| [0004](0004-internal-components-through-fragments.md) | Internal components render through fragments on the base class |
| [0005](0005-toasts-across-redirects.md) | Toasts survive a redirect in a short-lived cookie |
| [0006](0006-theme-adapter-stylesheets.md) | Themes may ship an adapter stylesheet for state styling |
| [0007](0007-grid-client-and-server-modes.md) | EGrid works in client mode or server mode, decided by its parameters |
| [0008](0008-test-runner-and-browsers.md) | Microsoft.Testing.Platform, and a configurable Chromium for browser tests |
| [0009](0009-emb0001-handler-state-analyzer.md) | How EMB0001 decides what a handler is and which state is stale (superseded by 0015) |
| [0010](0010-static-preview.md) | A static preview answers actions in the browser |
| [0011](0011-region-queries.md) | State kept in the URL updates one component with a region query |
| [0012](0012-advanced-tools.md) | How the spreadsheet, document editor and presentation fit the invariants and the package |
| [0013](0013-live-save-protocol.md) | Live saves are change sets, the last save wins, and a heartbeat syncs |
| [0014](0014-the-name.md) | The name is Emblazor, and what carries it |
| [0015](0015-handler-exceptions.md) | An exception in an action handler is answered by the action |
| [0016](0016-actions-in-templates.md) | A server action in a grid or tree template fails at render time |
| [0017](0017-action-forms-and-toasts-in-place.md) | Action forms and the toast region render in place, safely |
| [0018](0018-analyzers.md) | Which mistakes get an analyzer, and how EMB0001 and EMB0002 decide |
| [0021](0021-children-in-markup-order.md) | Columns and menu items register through wrappers, in markup order |
| [0022](0022-grid-filter-terms.md) | What a column filter term matches |
| [0023](0023-row-action-predicates.md) | Row actions can be hidden or disabled per row |
| [0024](0024-every-row-of-a-paged-grid.md) | Export and selection cover every page of a paged grid |
| [0025](0025-browser-baseline.md) | A stated browser baseline, and HTML for what a browser can't enhance |
| [0031](0031-slot-and-state-vocabulary.md) | One vocabulary for slots, state attributes and theme hooks |
| [0032](0032-default-theme-stylesheet.md) | The Default theme has its own stylesheet |
| [0033](0033-grid-names-and-quickgrid.md) | Which QuickGrid names the grid uses |
| [0034](0034-public-type-names.md) | Public types with general names take the E prefix, and duplicate enums are one |
| [0035](0035-common-parameters.md) | Common parameters and their names |
| [0036](0036-attribute-splatting.md) | Where unmatched attributes go, and which ids are kept |
| [0037](0037-composite-roles.md) | The runtime adds composite widget roles |
| [0038](0038-sidebar-dialog-and-dialog-headings.md) | The sidebar stays a dialog, and a dialog title stays an h2 |
| [0041](0041-localization.md) | Built-in strings follow the request culture, with a singular and a plural |
| [0042](0042-autocomplete-complex-options.md) | Autocomplete binds whole objects by key; multi-select is declined |
| [0043](0043-without-javascript.md) | What Confirm, server search and grid filters do without JavaScript |
| [0044](0044-stepper-data.md) | A stepper carries its data encrypted in the URL |
| [0045](0045-file-and-clipboard-corpus.md) | What the file and clipboard corpus covers, and how files are read |
| [0046](0046-playground.md) | The playground is a GitHub Codespace (superseded by 0049) |
| [0047](0047-browser-suite-engines.md) | The browser suite runs on three engines |
| [0048](0048-chart-layouts.md) | A chart is drawn twice, for wide and for narrow containers |
| [0049](0049-live-demo.md) | The live demo is the hosted gallery, not a playground |
