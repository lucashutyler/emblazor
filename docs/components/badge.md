# Badge

A small label for a status or a count.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/badge) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/BadgeDemo.razor)

## Variants

```razor
<div class="demo-row">
    <EBadge>New</EBadge>
    <EBadge Variant="BadgeVariant.Secondary">Draft</EBadge>
    <EBadge Variant="BadgeVariant.Outline">v2.1</EBadge>
    <EBadge Variant="BadgeVariant.Success">Active</EBadge>
    <EBadge Variant="BadgeVariant.Warning">Pending</EBadge>
    <EBadge Variant="BadgeVariant.Danger">Overdue</EBadge>
    <EBadge Variant="BadgeVariant.Info">Beta</EBadge>
</div>
```

## In context

```razor
<p>Inbox <EBadge Variant="BadgeVariant.Secondary">12</EBadge></p>
```

## EBadge parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The badge's text. |
| `Classes` | `BadgeClasses` |  | Classes added to the theme's for this instance. |
| `Variant` | `BadgeVariant` | `BadgeVariant.Primary` | The badge's color and emphasis. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
