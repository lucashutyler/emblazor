# Spinner

A loading indicator that's announced as a status with a hidden text label.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/spinner) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/SpinnerDemo.razor)

## Sizes

```razor
<div class="demo-row">
    <ESpinner Size="ESize.Small" />
    <ESpinner Size="ESize.Medium" />
    <ESpinner Size="ESize.Large" />
</div>
```

## Label

Label tells assistive technology what's loading. It isn't shown; it defaults to the Loading string.

```razor
<div class="demo-row">
    <ESpinner AriaLabel="Loading invoices" />
    <span>Loading invoices…</span>
</div>
```

## ESpinner parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | What's loading, for assistive technology. It isn't shown. Defaults to the Loading string. |
| `Classes` | `SpinnerClasses` |  | Classes added to the theme's for this instance. |
| `Size` | `ESize` | `ESize.Medium` | How large the spinner is. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
