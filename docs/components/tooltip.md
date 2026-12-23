# Tooltip

A short description that appears on hover and focus. It's linked to its anchor with aria-describedby, and without JavaScript CSS still reveals it.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/tooltip) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/TooltipDemo.razor)

## Text

Wrap the element the tooltip describes. It shows after a short delay and hides on Escape, blur or leaving.

```razor
<div class="demo-row">
    <ETooltip Text="Moves the conversation out of your inbox">
        <EButton Name="archive" OnClick="Archive" Variant="ButtonVariant.Outline">Archive</EButton>
    </ETooltip>
    <ETooltip Text="Opens the button gallery">
        <a href="/components/button">Buttons</a>
    </ETooltip>
</div>
```

## Placement

Top, Bottom, Start or End. It flips to the other side when there's no room.

```razor
<div class="demo-row">
    <ETooltip Text="Above" Placement="TooltipPlacement.Top"><EButton Variant="ButtonVariant.Secondary">Top</EButton></ETooltip>
    <ETooltip Text="Below" Placement="TooltipPlacement.Bottom"><EButton Variant="ButtonVariant.Secondary">Bottom</EButton></ETooltip>
    <ETooltip Text="Before" Placement="TooltipPlacement.Start"><EButton Variant="ButtonVariant.Secondary">Start</EButton></ETooltip>
    <ETooltip Text="After" Placement="TooltipPlacement.End"><EButton Variant="ButtonVariant.Secondary">End</EButton></ETooltip>
</div>
```

## Rich content

Content takes markup instead of Text. Keep it short; a tooltip can't hold anything interactive.

```razor
<ETooltip Placement="TooltipPlacement.Bottom">
    <ChildContent>
        <EButton Variant="ButtonVariant.Ghost" aria-label="Keyboard shortcut">⌘</EButton>
    </ChildContent>
    <Content>Press <kbd>Ctrl</kbd> + <kbd>K</kbd> to search</Content>
</ETooltip>
```

## ETooltip parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` (required) | `RenderFragment` |  | The element the tooltip describes, usually a button or link. It gets aria-describedby pointing at the tooltip. |
| `Classes` | `TooltipClasses` |  | Classes added to the theme's for this instance. |
| `Content` | `RenderFragment` |  | Tooltip content with markup, used instead of Text. Keep it short and non-interactive. |
| `Placement` | `TooltipPlacement` | `TooltipPlacement.Top` | Which side of the anchor the tooltip appears on. It flips to the other side when there's no room. |
| `Text` | `string` |  | The tooltip text. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
