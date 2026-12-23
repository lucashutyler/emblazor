# 0035: Which parameters components have in common, and what they're called

## Context

Some controls couldn't be disabled, no field could be read-only, a grid had no content for loading, and the same
idea went by different names.

## Decision

Names:

- **`Label`** is the visible text that names a control: a field, a progress bar, a menu's trigger, a row action,
  a breadcrumb.
- **`Title`** is the visible heading or name of a part of the page: a card, dialog, alert, column, tab, step,
  accordion item, nav group or chart.
- **`AriaLabel`** is a name only assistive technology reads. `Label` is never invisible.
- **`Text`** is left for body text that stands in for child content (`ETooltip.Text`, a tree's `ItemText`).

Gaps closed:

- `Disabled` on `EMenu`, `EChip` and `ENavLink`. The server refuses a disabled menu's and chip's actions.
- `ReadOnly` on `ETextField`, `ENumericField`, `EDateField`, `EDateTimeField` and `ETimeField`. A posted value is
  ignored, as for a disabled field.
- `LoadingContent` on `EGrid`, shown while `Items` is null. An `ItemsProvider` is awaited before the grid renders,
  so it has nothing to show while loading.

Gaps declined:

- **`Disabled` on `ERowAction`.** `IsDisabled` says which rows; `_ => true` says all of them.
- **`ReadOnly` on select, checkbox, switch, radio group, autocomplete and file upload.** HTML has no `readonly`
  for them, and one built in script would do nothing before the script runs. `Disabled` is the way.
- **`Size` beyond buttons, menus and spinners.** Each size is a slot every theme has to fill, and there's no design
  for large or small fields, tables or badges yet. `Class` and `Classes` adjust one instance, a derived theme all
  of them. Adding `Size` later breaks nothing.

## Consequences

- Renamed: `Label` on `ESpinner`, `ESpreadsheet`, `EDocumentEditor` and `EPresentation` to `AriaLabel`; `Text` on `EMenu`, `ERowAction` and `EBreadcrumb` to `Label`.
