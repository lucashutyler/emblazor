# Button

Buttons and links that run server actions, confirm first, open dialogs, and still work without JavaScript.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/button) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/ButtonDemo.razor)

## Variants

```razor
<div class="demo-row">
    <EButton Variant="ButtonVariant.Primary">Primary</EButton>
    <EButton Variant="ButtonVariant.Secondary">Secondary</EButton>
    <EButton Variant="ButtonVariant.Outline">Outline</EButton>
    <EButton Variant="ButtonVariant.Danger">Danger</EButton>
    <EButton Variant="ButtonVariant.Ghost">Ghost</EButton>
    <EButton Variant="ButtonVariant.Link">Link</EButton>
</div>
```

## Sizes

```razor
<div class="demo-row">
    <EButton Size="ESize.Small">Small</EButton>
    <EButton Size="ESize.Medium">Medium</EButton>
    <EButton Size="ESize.Large">Large</EButton>
    <EButton Disabled>Disabled</EButton>
    <EButton Href="/components/button#sizes" Variant="ButtonVariant.Outline">A link</EButton>
</div>
```

## Server actions

OnClick runs on the server. With JavaScript the button posts in the background and shows a spinner; without it, it's a plain form post.

```razor
<div class="demo-row">
    <EButton Name="greet" OnClick="Greet">Say hello</EButton>
    <EButton Name="purge" OnClick="Purge" Variant="ButtonVariant.Danger"
             Confirm="This can't be undone." ConfirmTitle="Purge the cache?">Purge cache</EButton>
    <EButton Name="fail" OnClick="Fail" Variant="ButtonVariant.Outline">Fail on the server</EButton>
</div>
```

## EButton parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The button's label. |
| `Classes` | `ButtonClasses` |  | Classes added to the theme's for this instance. |
| `Confirm` | `string` |  | Asks for confirmation first. Without JavaScript, an OnClick posts and the page asks before it runs. A button without OnClick, such as a form's submit button, asks only with JavaScript. |
| `ConfirmTitle` | `string` |  | The heading of the confirmation dialog. |
| `Disabled` | `bool` |  | Disables the button. A disabled button also refuses its server action. |
| `Href` | `string` |  | Renders a link styled as a button. |
| `Name` | `string` |  | Identifies this button's action on the page. Required when several buttons on one page have an OnClick. |
| `OnClick` | `EventCallback` |  | Runs on the server when the button is clicked. Works without JavaScript as a plain form post. |
| `OpenDialog` | `string` |  | Opens the EDialog with this Name. Uses invoker commands, so it needs no JavaScript in current browsers. |
| `Size` | `ESize` | `ESize.Medium` | How large the button is. |
| `Type` | `ButtonType` | `ButtonType.Button` | The native button type. Ignored when OnClick is set, because the button then submits its action. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | The button's color and emphasis. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
