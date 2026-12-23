# Breadcrumbs

A trail of links to where the current page sits, marked up as an ordered list in a labelled nav, with separators drawn by CSS.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/breadcrumbs) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/BreadcrumbsDemo.razor)

## Breadcrumbs

The last step is the current page, with aria-current="page". A step without Href is plain text.

```razor
<EBreadcrumbs>
    <EBreadcrumb Href="/components/button" Label="Components" />
    <EBreadcrumb Label="Navigation" />
    <EBreadcrumb Label="Breadcrumbs" />
</EBreadcrumbs>
```

## Custom content

ChildContent replaces Text, e.g. for an icon. A current step with an Href stays a link.

```razor
<EBreadcrumbs AriaLabel="You are here">
    <EBreadcrumb Href="/components/app-shell/preview">
        <span style="display: inline-flex; align-items: center; gap: 0.375rem">@DemoIcons.Home Home</span>
    </EBreadcrumb>
    <EBreadcrumb Href="/components/app-shell/preview/reports" Label="Reports" />
    <EBreadcrumb Href="/components/breadcrumbs" Label="Quarterly sales" />
</EBreadcrumbs>
```

## EBreadcrumbs parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the navigation landmark. Defaults to the localized "Breadcrumb". |
| `ChildContent` | `RenderFragment` |  | The EBreadcrumb steps, from the top level down to the current page. |
| `Classes` | `BreadcrumbsClasses` |  | Classes added to the theme's for this instance. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EBreadcrumb parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The step's content, e.g. an icon and text. |
| `Href` | `string` |  | Where the step links to. Without it, the step is plain text. |
| `Label` | `string` |  | The step's text. Ignored when ChildContent is set. |
