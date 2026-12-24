# Card

A surface with a header, body and footer. With an Href the whole card is a link, and its title is the link's accessible name.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/card) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/CardDemo.razor)

## Parts

Title, Description and Actions form the header; ChildContent is the body; Footer sits at the bottom.

```razor
<ECard Title="Team plan" Description="Billed yearly" HeadingLevel="3">
    <Actions>
        <EMenu Name="plan" AriaLabel="Plan options" Variant="ButtonVariant.Ghost" Size="ESize.Small">
            <Trigger>⋯</Trigger>
            <ChildContent>
                <EMenuItem Name="renew" OnClick="Renew">Renew now</EMenuItem>
                <EMenuItem Href="/components/card">Compare plans</EMenuItem>
            </ChildContent>
        </EMenu>
    </Actions>
    <ChildContent>
        <p>Up to 25 seats, priority support and single sign-on.</p>
    </ChildContent>
    <Footer>
        <EButton Name="upgrade" OnClick="Upgrade" Size="ESize.Small">Upgrade</EButton>
        <EButton Name="cancel" OnClick="Cancel" Size="ESize.Small" Variant="ButtonVariant.Ghost">Cancel</EButton>
    </Footer>
</ECard>
```

## Linked cards

Href makes the whole card clickable. The title is the link, so a screen reader hears a short name, not the whole card. Actions and the footer stay clickable.

```razor
<div class="demo-grid">
    <ECard Title="Buttons" Description="Actions and links" Href="/components/button">
        <Header><EBadge Variant="BadgeVariant.Info">Actions</EBadge></Header>
        <ChildContent>Server actions, confirmation and pending states.</ChildContent>
    </ECard>
    <ECard Title="Menus" Description="Dropdowns on the Popover API" Href="/components/menu">
        <Header><EBadge Variant="BadgeVariant.Secondary">Overlays</EBadge></Header>
        <ChildContent>Keyboard navigation and typeahead.</ChildContent>
        <Footer><a href="/components/tooltip">Also see tooltips</a></Footer>
    </ECard>
</div>
```

## ECard parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Actions` | `RenderFragment` |  | Controls at the end of the header, such as an EMenu. They stay clickable on a linked card. |
| `ChildContent` | `RenderFragment` |  | The card's body. |
| `Classes` | `CardClasses` |  | Classes added to the theme's for this instance. |
| `Description` | `string` |  | A line of supporting text under the title. |
| `Footer` | `RenderFragment` |  | Content at the bottom, such as buttons. It stays clickable on a linked card. |
| `Header` | `RenderFragment` |  | Extra content at the top of the header, before the title, such as an icon or a badge. |
| `HeadingLevel` | `int` | `3` | The level of the title's heading, 1 to 6, to fit the outline of the page around the card. |
| `Href` | `string` |  | Makes the whole card a link. The Title is the link, so assistive technology reads a short link name instead of the whole card, and its click area is stretched over the card. |
| `Title` | `string` |  | The card's heading. With Href it's also the link text. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
