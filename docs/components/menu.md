# Menu

A dropdown menu of links and server actions on the Popover API, with full keyboard support. Without JavaScript it still opens, and its items are plain links and form posts.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/menu) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/MenuDemo.razor)

## Links

Items with an Href are links. Labels and dividers group them.

```razor
<EMenu Label="Go to">
    <EMenuLabel>Components</EMenuLabel>
    <EMenuItem Href="/components/button">Button</EMenuItem>
    <EMenuItem Href="/components/tooltip">Tooltip</EMenuItem>
    <EMenuItem Href="/components/alert">Alert</EMenuItem>
    <EMenuDivider />
    <EMenuItem Href="/components/card" Disabled>Card (coming soon)</EMenuItem>
</EMenu>
```

## Server actions

Items with an OnClick run on the server through the menu's single form. Confirm asks first, Danger marks destructive items and Disabled items can't be chosen, not even by a crafted post.

```razor
<EMenu Name="document" Label="Document" Variant="ButtonVariant.Primary">
    <EMenuItem Name="publish" OnClick="Publish">Publish</EMenuItem>
    <EMenuItem Name="duplicate" OnClick="Duplicate">Duplicate</EMenuItem>
    <EMenuItem Name="lock" OnClick="Lock" Disabled>Lock (needs admin)</EMenuItem>
    <EMenuDivider />
    <EMenuItem Name="delete" OnClick="Delete" Danger Confirm="Delete this document? This can't be undone.">Delete</EMenuItem>
</EMenu>
```

## Custom trigger

Trigger replaces the button's content, here with an icon. Give it an AriaLabel; Variant and Size style the button.

```razor
<div class="demo-row">
    <EMenu AriaLabel="More options" Variant="ButtonVariant.Ghost" Size="ESize.Small">
        <Trigger>
            <svg width="16" height="16" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><circle cx="12" cy="5" r="2" /><circle cx="12" cy="12" r="2" /><circle cx="12" cy="19" r="2" /></svg>
        </Trigger>
        <ChildContent>
            <EMenuItem Href="/components/menu#links">Jump to links</EMenuItem>
            <EMenuItem Href="/components/menu#server-actions">Jump to actions</EMenuItem>
        </ChildContent>
    </EMenu>
    <EMenu Label="Small secondary" Variant="ButtonVariant.Secondary" Size="ESize.Small">
        <EMenuItem Href="/components/button">Buttons</EMenuItem>
    </EMenu>
    <EMenu Label="Disabled" Disabled>
        <EMenuItem Href="/components/button">Buttons</EMenuItem>
    </EMenu>
</div>
```

## One menu per row

Each menu needs a stable Name. The handler's closure gets the row it was rendered for, because the page renders the same rows again for the post.

```razor
<div class="demo-stack">
    @foreach (var person in People.Query().Take(3))
    {
        <div class="demo-row">
            <span>@person.Name</span>
            <EMenu Name="@($"person-{person.Id}")" Label="Actions" Size="ESize.Small">
                <EMenuItem Href="@($"/components/card?person={person.Id}")">View</EMenuItem>
                <EMenuItem Name="email" OnClick="() => Email(person.Id)">Send a welcome email</EMenuItem>
            </EMenu>
        </div>
    }
</div>
```

## EMenu parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the trigger button for assistive technology when its content isn't text. |
| `ChildContent` | `RenderFragment` |  | The menu's EMenuItem, EMenuDivider and EMenuLabel children. |
| `Classes` | `MenuClasses` |  | Classes added to the theme's for this instance. |
| `Disabled` | `bool` |  | Keeps the menu shut. The server refuses its items' actions too. |
| `Label` | `string` |  | The text of the default trigger button, which is followed by a chevron. |
| `Name` | `string` |  | Identifies the menu's actions on the page. Required when several menus on one page have items with an OnClick. |
| `Size` | `ESize` | `ESize.Medium` | The trigger button's size. |
| `Trigger` | `RenderFragment` |  | Custom content for the trigger button, such as an icon. Give a trigger without text an AriaLabel. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Outline` | The trigger button's look. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EMenuItem parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The item's label. |
| `Classes` | `MenuClasses` |  | Extra classes for this one, added to the theme's and the parent's. |
| `Confirm` | `string` |  | Asks for confirmation before OnClick runs. Without JavaScript the page asks after the item posts. |
| `Danger` | `bool` |  | Styles the item as destructive. |
| `Disabled` | `bool` |  | Shows the item but doesn't let anyone choose it. The server refuses a disabled item's action too. |
| `Href` | `string` |  | Makes the item a link. |
| `Name` | `string` |  | Identifies the item within its menu. Required with OnClick. |
| `OnClick` | `EventCallback` |  | Runs on the server when the item is chosen. Without JavaScript it's a plain form post through the menu's form. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EMenuLabel parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The heading text for the items that follow. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EMenuDivider parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
