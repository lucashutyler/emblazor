# Document editor

A document editor with headings, lists, links, images and tables that saves as it's written in. A paragraph belongs to whoever is writing in it, so several people can work on one document.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/document-editor) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/DocumentEditorDemo.razor)

## Editing

Type, or start a line with #, -, 1. or [ ] for a heading or a list. Paste from Word, Google Docs, a web page or a spreadsheet, drop in an image, or open a Markdown file. Open this page in two tabs to see the other one's changes arrive.

```razor
<EDocumentEditor Name="proposal" DocumentId="proposal" AriaLabel="Proposal" DocumentProvider="OpenAsync" OnSave="Save" OnImageUpload="Images.ReceiveAsync" />
```

## Read-only

Without OnSave nothing can be edited. What others change still shows.

```razor
<EDocumentEditor Name="proposal-view" DocumentId="proposal" AriaLabel="Proposal, read-only" DocumentProvider="OpenAsync" />
```

## EDocumentEditor parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `DocumentId` (required) | `string` |  | Identifies the document. A save or a sync from a page that shows another one is refused, so derive it from what DocumentProvider opens. |
| `DocumentProvider` (required) | `Func<CancellationToken, Task<TextDocument>>` |  | Opens the document. Called to render the page and for every read, but not for a save. |
| `Classes` | `DocumentClasses` |  | Classes added to the theme's, per slot. |
| `OnSave` | `EventCallback<TextDocumentChanges>` |  | Stores a change set. Without it the document is read-only. |
| `AriaLabel` | `string` |  | What the document is, for assistive technology. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `EditorName` | `string` |  | The name other people see on what this person is editing. Read on the server for every request. |
| `MaxImageSize` | `long` | `10485760` | The largest image accepted, in bytes. |
| `Name` | `string` |  | Identifies the component on the page. Required when a page has more than one of the same type. |
| `OnImageUpload` | `EventCallback<ImageUpload>` |  | Receives an image someone chose, dropped or pasted. Store it and call Accept with the address to show it from. Without it, images can't be added. |
