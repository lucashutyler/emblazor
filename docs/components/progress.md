# Progress

A native <progress> bar with a label: determinate with a Value, indeterminate without one.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/progress) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/ProgressDemo.razor)

## Determinate

Value runs from 0 to Max (100 by default). The label shows the percentage.

```razor
<div class="demo-stack">
    <EProgress Value="45" Label="Uploading report.pdf" />
    <EProgress Value="3" Max="8" Label="Steps completed" />
    <EProgress Value="100" Label="Done" />
</div>
```

## Indeterminate

Leave Value null while the amount of work isn't known.

```razor
<div class="demo-stack">
    <EProgress Label="Preparing the export" />
    <EProgress AriaLabel="Loading people" />
</div>
```

## EProgress parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the bar for assistive technology when there's no Label. Defaults to the Loading string. |
| `Classes` | `ProgressClasses` |  | Classes added to the theme's for this instance. |
| `Label` | `string` |  | A visible label above the bar, shown with the percentage done. |
| `Max` | `double` |  | The value that means complete. |
| `Value` | `double?` |  | How much is done, from 0 to Max. Leave it null while the amount isn't known, for an indeterminate bar. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
