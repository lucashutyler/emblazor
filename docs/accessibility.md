# Accessibility

What each component does for keyboard and screen-reader users, compared with the
[WAI-ARIA Authoring Practices](https://www.w3.org/WAI/ARIA/apg/patterns/) (APG). The lists come from the code and the
browser tests. **No manual screen-reader pass has been recorded yet**; the [script](#manual-screen-reader-pass) for one
is at the end.

axe runs on every gallery page in every theme, light and dark (`ThemeAccessibilityScanTests`).

ARIA roles for composite widgets (grid, menu, tree, tabs, combobox) are added when the runtime starts. Without
JavaScript the page is plain tables, links, lists and form controls.

## Checklist

### Fields: ETextField, ENumericField, date and time fields, ECheckbox, ESwitch, ERadioGroup, ESelect

Pattern: native form controls; APG switch and radio group.

- [x] Native controls and keys. Each has a `<label>` or, for a radio group, a `<legend>`.
- [x] Hint and error are linked with `aria-describedby`; refused values get `aria-invalid`; required ones `required`,
  with the visible mark hidden from screen readers.
- [x] ESwitch is a checkbox with `role="switch"`.
- [x] An error or a save that arrives after focus has left is announced, with the field's label.

### EForm

- [x] A refused submit moves focus to the first invalid control, or to the error summary (`role="alert"`, focusable)
  when no control is at fault.
- [x] The form is `aria-busy` while it's being saved.

### EButton, EBadge, ECard, ESpinner, EProgress, ERegion, EBreadcrumbs, ENavMenu, EPagination

- [x] Buttons are `<button>`, links are `<a>`. A pending button can't be pressed twice.
- [x] Spinner has a name; progress is a `<progress>` with a label.
- [x] Breadcrumbs, nav menu and pagination are labelled `<nav>` landmarks with `aria-current` on the current page.
- [x] A card that is a link has one link, stretched over the card.
- [x] Badge is text only.

### EAlert, EChip

- [x] Alert level sets `role="alert"` or `status`. Remove and close buttons are named.
- [x] Focus moves to a neighbouring control when a focused chip or alert is dismissed.

### EAccordion

Pattern: APG disclosure.

- [x] `<details>` and `<summary>`: Enter and Space toggle, and the browser exposes the expanded state.

### EAppShell

- [x] Skip link to a focusable `<main>`; labelled landmarks.
- [x] The drawer is a modal `<dialog>`: focus is trapped, Escape closes it, focus returns to the menu button.
- [x] The menu button's expanded state is the browser's own, from the invoker command.

### EDialog and confirmation

Pattern: APG dialog (modal) and alert dialog.

- [x] Native modal: focus trap, Escape, focus returned to what opened it.
- [x] Named by its title; a confirmation is described by its message and, for a destructive action, starts on Cancel.

### EMenu

Pattern: APG menu button.

- [x] `aria-haspopup`, `aria-expanded`, `aria-controls`. Down and Up open on the first and last item.
- [x] Up, Down, Home, End, typeahead; Enter and Space activate, links included; Escape returns focus; Tab closes.
- [ ] Deviation: disabled items are skipped. APG suggests leaving them focusable.
- Not offered: submenus, checkbox and radio items.

### ETabs

Pattern: APG tabs, automatic activation.

- [x] One tab stop; Left and Right (mirrored right to left), Home, End; Space and Enter on link tabs.
- [x] `aria-selected`; panels are focusable.
- Not offered: vertical tabs.

### EStepper

- [x] Each step's panel is named, and takes focus after moving to it.

### EAutocomplete

Pattern: APG combobox with list autocomplete.

- [x] `role="combobox"` with `aria-expanded`, `aria-controls`, `aria-activedescendant`.
- [x] Down, Up, Alt+Down, Alt+Up, Home, End, Page Up, Page Down, Enter, Escape (close, then clear), Tab (accepts an
  option highlighted by key).
- [x] Searching, no matches, errors and the number of results are announced. Input methods aren't interrupted.

### EGrid

Pattern: APG grid where cells are editable or rows have actions or selection; otherwise a table.

- [x] One tab stop. Arrows, Home, End, Ctrl+Home, Ctrl+End, Page Up and Page Down (ten rows), over data, selection and
  action cells.
- [x] Enter, F2 or typing edits; Enter saves, Escape cancels, Tab saves and moves. A cell's select waits for Enter or
  Tab when its value was chosen with the keyboard.
- [x] `aria-sort`, `aria-selected`, `aria-multiselectable`, `aria-readonly`; named editors; errors in `role="alert"`.
- [x] Saved, removed and row counts are announced. Focus stays in the grid after a row is replaced or removed.
- [x] Columns: Left, Right and Home on a header's resize handle; Alt+Shift+Left and Right on a header to reorder.
- [ ] Nothing on screen says those column keys exist.

### ETreeView

Pattern: APG tree view.

- [x] One tab stop. Up, Down, Right, Left (mirrored right to left), Home, End, `*`, typeahead, Enter, Space.
- [x] `aria-level`, `aria-expanded`, `aria-selected`, `aria-busy`; loaded children are announced.
- [x] Enter follows a row's first link, which isn't a tab stop of its own. Further links in a row still are.
- Not offered: range selection with Shift and the arrows (optional in APG).

### ETooltip

Pattern: APG tooltip.

- [x] `role="tooltip"` and `aria-describedby`; opens on focus and hover; the pointer can move onto it; Escape closes it
  and not the dialog around it.
- [x] Follows its anchor when the page scrolls. After a touch it stays until a touch elsewhere.

### EToast

- [x] A labelled region; errors are `alert`, the rest `status`. Waits while hovered or focused. Close buttons are named,
  and focus moves on when a focused toast leaves. Usable over a modal dialog.
- [ ] Toasts leave after a fixed time, which people can't turn off or extend (WCAG 2.2.1). Errors that need action are
  also shown where they happened.
- [ ] No shortcut to the region; it is reached as a landmark.
- [ ] The region and each toast are both live. Check for double announcements in the screen-reader pass.

### EFileUpload

- [x] The native file input is the keyboard path; the drop zone only adds to it.
- [x] Remove buttons are named for their file, and focus returns to the input. Added and removed files and a finished
  upload are announced; errors are linked to the input.
- [ ] An upload in progress can't be cancelled.

### EChart

- [x] Named by its title and description, with a visually hidden data table.
- [x] One tab stop over the marks: arrows, Home, End; Escape hides the value. Legend entries are toggle buttons.

### ESpreadsheet, EDocumentEditor, EPresentation

Patterns: APG toolbar, menu and grid.

- [x] The toolbar is one tab stop: Left, Right, Home, End.
- [x] Menus say whether they're open; arrows, Home, End, Escape, Tab.
- [x] Spreadsheet: arrows, Ctrl+arrows, Shift to extend, Page Up and Down, Home, End, Enter or F2 to edit, Delete,
  typing. Sheet tabs: Left, Right, F2 to rename.
- [x] Document: Ctrl or Cmd with Z, Y, B, I, U and K; Ctrl+Alt+0 to 3 for headings; Alt+Shift+Up and Down move blocks.
  Tab indents lists and moves between table cells; Escape then Tab leaves.
- [x] Presentation: on the slide, arrows move (Shift resizes, Alt rotates), Enter or F2 edits text, Escape, Delete,
  Ctrl+A and D. In the slide list, arrows, Home, End, Alt or Ctrl with arrows to reorder, Delete, Ctrl+D, Enter. In a
  show, arrows, Home, End.
- [ ] Menus don't move by typed letter.
- [ ] The spreadsheet's and presentation's toolbars carry `role="toolbar"` before the runtime starts.

## Manual screen-reader pass

Not done yet. Run it with VoiceOver and Safari, and with NVDA and Firefox or Chrome, on the gallery:

```bash
dotnet run --project samples/Emblazor.Sample
```

Use the keyboard only. On each page under `/components`, note anything not said, said twice, or said wrongly.

| Page | Do | Expect to hear |
|------|----|----------------|
| Text, numeric, date, select, checkbox, switch, radio | Tab through; change a saving field and leave at once | Label, hint, required; the save or error with the field's label |
| Form | Submit it empty | The first invalid field and its message |
| Button, chip, alert | Press; dismiss each | Pending, then the result; where focus went |
| Dialog | Open, Tab around, Escape; delete something that asks first | Title; Cancel is focused; focus returns |
| Menu, tabs, accordion, stepper | Open and move by keys | Menu, selected tab, expanded or collapsed, step name |
| Autocomplete | Type, arrow, accept | Result count, the highlighted option, the chosen value |
| Grid | Arrow around; edit a cell; sort; filter; select; delete a row | Headers, sort order, "saved", row count, selection, "removed" |
| Tree view | Expand a lazy node; select | Level, expanded, items loaded, selected |
| Tooltip, toast | Focus an anchor; raise toasts, one over a dialog | The description; each toast once |
| File upload | Choose two files, remove one, upload | Added, removed, upload complete, errors |
| Chart | Tab in, arrow over marks, toggle the legend | Each value; pressed state |
| App shell | Skip link; open the drawer at a narrow width | Landmarks; drawer opens and closes |
| Spreadsheet, document, presentation | Toolbar, a menu, edit, move between areas | Button names and pressed states; cell address and value; save status |

Record the date, versions, and findings here.
