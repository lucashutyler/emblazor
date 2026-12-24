# Chip

Compact tags that can be removed in the browser only or through a server OnRemove action.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/chip) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/ChipDemo.razor)

## Static

```razor
<div class="demo-row">
    <EChip>Design</EChip>
    <EChip>Engineering</EChip>
    <EChip>Sales</EChip>
    <EChip Removable Disabled>Can't be removed</EChip>
</div>
```

## Removable in the browser

Removable takes the chip away without a request. The button needs JavaScript, so it only appears once the runtime runs.

```razor
<div class="demo-row">
    <EChip Removable>Remote</EChip>
    <EChip Removable>Full-time</EChip>
    <EChip Removable>Senior</EChip>
</div>
```

## Removed on the server

OnRemove runs on the server. The chip disappears right away and comes back with an error if the server fails. Each chip needs a stable Name. Without JavaScript the button posts the page. (The demo doesn't store anything, so the chips return on reload.)

```razor
<div class="demo-row">
    @foreach (var department in Enum.GetValues<Department>())
    {
        <EChip Name="@($"department-{department}")" OnRemove="() => Remove(department)">@OrgNode.DisplayName(department)</EChip>
    }
    <EChip Name="locked" OnRemove="RemoveLocked">Locked</EChip>
</div>
```

## EChip parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The chip's text. |
| `Classes` | `ChipClasses` |  | Classes added to the theme's for this instance. |
| `Disabled` | `bool` |  | Shows the remove button but doesn't let anyone use it. The server refuses a removal too. |
| `Name` | `string` |  | Identifies the chip's action on the page. Required when several chips on one page have an OnRemove. |
| `OnRemove` | `EventCallback` |  | Runs on the server when someone removes the chip, and adds the remove button. The chip disappears right away and comes back with an error if the server fails. Without JavaScript it's a plain form post. |
| `Removable` | `bool` |  | Adds a remove button that takes the chip away in the browser only. It needs JavaScript, so it's hidden until the runtime starts. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
