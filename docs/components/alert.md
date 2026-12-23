# Alert

Inline messages in four levels. Warnings and errors are announced right away; dismissal happens in the browser.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/alert) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/AlertDemo.razor)

## Levels

```razor
<div class="demo-stack">
    <EAlert Level="EMessageLevel.Info" Title="Heads up">The report runs every night at 2:00.</EAlert>
    <EAlert Level="EMessageLevel.Success" Title="Saved">Your changes are live.</EAlert>
    <EAlert Level="EMessageLevel.Warning" Title="Almost full">You've used 92% of your storage.</EAlert>
    <EAlert Level="EMessageLevel.Error" Title="Couldn't sync">The server didn't answer. Try again in a minute.</EAlert>
</div>
```

## Icon and dismissal

Icon takes any markup, usually an SVG. Dismissible adds a button that only appears once JavaScript runs.

```razor
<div class="demo-stack">
    <EAlert Level="EMessageLevel.Info" Dismissible>
        <Icon>
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10" /><path d="M12 16v-4" /><path d="M12 8h.01" /></svg>
        </Icon>
        <ChildContent>A new version is available. <a href="/components/alert">See what's new</a>.</ChildContent>
    </EAlert>
    <EAlert Level="EMessageLevel.Error" Title="Payment failed" Dismissible>
        <Icon>
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10" /><path d="m15 9-6 6" /><path d="m9 9 6 6" /></svg>
        </Icon>
        <ChildContent>
            <p>The card was declined.</p>
            <p>Update your billing details to keep your plan.</p>
        </ChildContent>
    </EAlert>
</div>
```

## EAlert parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The message. |
| `Classes` | `AlertClasses` |  | Classes added to the theme's for this instance. |
| `Dismissible` | `bool` |  | Adds a button that hides the alert in the browser. It needs JavaScript, so it's hidden until the runtime starts. |
| `Icon` | `RenderFragment` |  | A decorative icon shown before the message, such as an SVG. |
| `Level` | `EMessageLevel` | `EMessageLevel.Info` | How important the message is. Warnings and errors are announced right away (role="alert"); the others politely. |
| `Title` | `string` |  | A short heading above the message. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
