# Spreadsheet

A spreadsheet with formulas that saves as it's edited. Several people can edit at once, and rows are loaded as they come near, however many there are.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/spreadsheet) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/SpreadsheetDemo.razor)

## A workbook held whole

Load and store the workbook as one value. Saves send only what changed, and a formula's result is calculated in the browser. Open this page in two tabs to see edits and cells in use arrive.

```razor
<ESpreadsheet Name="budget" DocumentId="budget" AriaLabel="Department budget" DocumentProvider="OpenBudgetAsync" OnSave="SaveBudget" />
```

## A million rows

An IWorkbookStore over a database reads and writes only the rows it's asked for. Scroll anywhere: rows load when scrolling slows, well ahead of what's in view. The sample's LedgerStore is a complete one to start from.

```razor
<ESpreadsheet Name="ledger" DocumentId="ledger" AriaLabel="Ledger" DocumentProvider="OpenLedgerAsync" OnSave="SaveLedgerAsync" />
```

## Read-only

Without OnSave nothing can be edited. Formulas are still calculated, and the sheet can still be copied from.

```razor
<ESpreadsheet Name="budget-view" DocumentId="budget" AriaLabel="Department budget, read-only" DocumentProvider="OpenBudgetAsync" />
```

## ESpreadsheet parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `DocumentProvider` (required) | `Func<CancellationToken, Task<IWorkbookStore>>` |  | Opens the workbook: a Workbook, or your own IWorkbookStore for sheets too large to load whole. Called to render the page and for every read, but not for a save. |
| `DocumentId` (required) | `string` |  | Identifies the document. A save or a sync from a page that shows another one is refused, so derive it from what DocumentProvider opens. |
| `Classes` | `SpreadsheetClasses` |  | Classes added to the theme's, per slot. |
| `OnSave` | `EventCallback<WorkbookChanges>` |  | Stores a change set. Without it the spreadsheet is read-only. |
| `AriaLabel` | `string` |  | What the document is, for assistive technology. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `EditorName` | `string` |  | The name other people see on what this person is editing. Read on the server for every request. |
| `Name` | `string` |  | Identifies the component on the page. Required when a page has more than one of the same type. |
