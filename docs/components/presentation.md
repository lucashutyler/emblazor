# Presentation

Slides with text, shapes, tables and images that save as they're edited, and show full screen. An element belongs to whoever is changing it, so several people can work on one presentation.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/presentation) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/PresentationDemo.razor)

## Editing

Drag, resize and turn what's on a slide, or select it and press Enter to write. Drag a slide in the list to reorder it, paste a spreadsheet range as a table, and press Present to show it full screen.

```razor
<EPresentation Name="kickoff" DocumentId="kickoff" AriaLabel="Kickoff" DocumentProvider="OpenAsync" OnSave="Save" OnImageUpload="Images.ReceiveAsync" />
```

## Read-only

Without OnSave nothing can be edited. It can still be presented, and what others change still shows.

```razor
<EPresentation Name="kickoff-view" DocumentId="kickoff" AriaLabel="Kickoff, read-only" DocumentProvider="OpenAsync" />
```

## EPresentation parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `DocumentId` (required) | `string` |  | Identifies the document. A save or a sync from a page that shows another one is refused, so derive it from what DocumentProvider opens. |
| `DocumentProvider` (required) | `Func<CancellationToken, Task<Deck>>` |  | Opens the document. Called to render the page and for every read, but not for a save. |
| `Classes` | `DeckClasses` |  | Classes added to the theme's, per slot. |
| `OnSave` | `EventCallback<DeckChanges>` |  | Stores a change set. Without it the presentation is read-only, and can still be shown. |
| `AriaLabel` | `string` |  | What the document is, for assistive technology. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `EditorName` | `string` |  | The name other people see on what this person is editing. Read on the server for every request. |
| `MaxImageSize` | `long` | `10485760` | The largest image accepted, in bytes. |
| `Name` | `string` |  | Identifies the component on the page. Required when a page has more than one of the same type. |
| `OnImageUpload` | `EventCallback<ImageUpload>` |  | Receives an image someone chose, dropped or pasted. Store it and call Accept with the address to show it from. Without it, images can't be added. |
