# Nav menu

Sidebar navigation whose current link is worked out on the server from the URL, with icons, badges and collapsible groups built on details and summary.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/nav-menu) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/NavMenuDemo.razor)

## Navigation

The link for this page has aria-current="page", and its group is expanded because it contains it. Other groups start collapsed unless they're Open.

```razor
<div style="width: 16rem">
    <ENavMenu AriaLabel="Components">
        <ENavLink Href="/components/app-shell" Icon="DemoIcons.Layers">App shell</ENavLink>
        <ENavLink Href="/components/breadcrumbs" Icon="DemoIcons.Home" Badge="New">Breadcrumbs</ENavLink>
        <ENavLink Href="/components/card" Icon="DemoIcons.Inbox" Disabled>Archive (coming soon)</ENavLink>
        <ENavGroup Title="Navigation" Icon="DemoIcons.Compass">
            <ENavLink Href="/components/nav-menu">Nav menu</ENavLink>
            <ENavLink Href="/components/tabs">Tabs</ENavLink>
        </ENavGroup>
        <ENavGroup Title="Layout" Icon="DemoIcons.Inbox">
            <ENavLink Href="/components/accordion">Accordion</ENavLink>
            <ENavGroup Title="More">
                <ENavLink Href="/components/app-shell/preview">Shell preview</ENavLink>
            </ENavGroup>
        </ENavGroup>
        <ENavGroup Title="Actions" Icon="DemoIcons.Settings" Open>
            <ENavLink Href="/components/button" Badge="3">Button</ENavLink>
        </ENavGroup>
    </ENavMenu>
</div>
```

## Matching

By default (Prefix) a link is also current on the pages below it, segment by segment, as Projects is for projects/new in the app shell preview. Match="NavLinkMatch.All" needs the exact page. Query strings and fragments never matter.

```razor
<div style="width: 16rem">
    <ENavMenu AriaLabel="Matching examples">
        <ENavLink Href="/components/nav-menu">This page, Prefix</ENavLink>
        <ENavLink Href="/components/nav-menu?view=compact" Match="NavLinkMatch.All">This page with a query, All</ENavLink>
        <ENavLink Href="/components/app-shell" Match="NavLinkMatch.All">Another page, All</ENavLink>
    </ENavMenu>
</div>
```

## ENavMenu parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the navigation landmark, e.g. Main. Needed when a page has more than one. |
| `ChildContent` | `RenderFragment` |  | The menu's ENavLink and ENavGroup items. |
| `Classes` | `NavMenuClasses` |  | Classes for the menu and every link and group in it. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## ENavLink parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Href` (required) | `string` |  | Where the link goes. |
| `Badge` | `string` |  | Short text after the link text, such as a count or New. |
| `ChildContent` | `RenderFragment` |  | The link text. |
| `Classes` | `NavMenuClasses` |  | Extra classes for this one, added to the theme's and the parent's. |
| `Disabled` | `bool` |  | Shows the link but doesn't let anyone follow it. |
| `Icon` | `RenderFragment` |  | An icon before the text, e.g. an inline SVG. It's hidden from assistive technology. |
| `Match` | `NavLinkMatch` | `NavLinkMatch.Prefix` | How the current URL must match Href for the link to be current: Prefix (the default) also matches pages below it; All matches only that page. Query strings and fragments are ignored. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## ENavGroup parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Title` (required) | `string` |  | The group's heading. |
| `ChildContent` | `RenderFragment` |  | The group's ENavLink and nested ENavGroup items. |
| `Classes` | `NavMenuClasses` |  | Extra classes for this one, added to the theme's and the parent's. |
| `Icon` | `RenderFragment` |  | An icon before the title. It's hidden from assistive technology. |
| `Open` | `bool` |  | Starts expanded. A group that contains the current page is always expanded. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
