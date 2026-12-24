# App shell

Page chrome with a header, a sidebar that turns into a drawer on narrow screens, the main content and a footer. It works without JavaScript and survives enhanced navigation.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/app-shell) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/AppShellDemo.razor)

## Responsive shell

The preview is a page of its own, framed so it doesn't take over this one. On wide frames the sidebar sits beside the content and sticks below the sticky header; follow its links to see the current page highlighted.

```razor
<EAppShell Sticky SidebarWidth="15rem">
    <Header>
        <a class="preview-brand" href="/components/app-shell/preview">@DemoIcons.Flame Acme</a>
        <div class="preview-actions">
            <EButton Variant="ButtonVariant.Ghost" Size="ESize.Small" Href="/components/app-shell/preview/help">Help</EButton>
            <EButton Size="ESize.Small" Href="/components/app-shell/preview/projects/new">New project</EButton>
        </div>
    </Header>
    <Sidebar>
        <ENavMenu AriaLabel="Main">
            <ENavLink Href="/components/app-shell/preview" Match="NavLinkMatch.All" Icon="DemoIcons.Home">Dashboard</ENavLink>
            <ENavLink Href="/components/app-shell/preview/inbox" Icon="DemoIcons.Inbox" Badge="12">Inbox</ENavLink>
            <ENavLink Href="/components/app-shell/preview/projects" Icon="DemoIcons.Layers">Projects</ENavLink>
            <ENavGroup Title="Reports" Icon="DemoIcons.Chart">
                <ENavLink Href="/components/app-shell/preview/reports/sales">Sales</ENavLink>
                <ENavLink Href="/components/app-shell/preview/reports/traffic">Traffic</ENavLink>
            </ENavGroup>
            <ENavLink Href="/components/app-shell/preview/team" Icon="DemoIcons.Users">Team</ENavLink>
            <ENavLink Href="/components/app-shell/preview/settings" Icon="DemoIcons.Settings">Settings</ENavLink>
        </ENavMenu>
    </Sidebar>
    <ChildContent>
        <EBreadcrumbs AriaLabel="Preview breadcrumb">
            <EBreadcrumb Href="/components/app-shell/preview" Label="Acme" />
            @foreach (var (href, text) in Trail)
            {
                <EBreadcrumb Href="@href" Label="@text" />
            }
        </EBreadcrumbs>
        <h1 class="preview-title">@CurrentTitle</h1>
        <p class="preview-lead">Resize the frame or the window: below 48rem the sidebar becomes a drawer behind the menu button.</p>
        <div class="preview-cards">
            @for (var i = 1; i <= 9; i++)
            {
                <div class="preview-card">Card @i</div>
            }
        </div>
    </ChildContent>
    <Footer>© 2026 Acme, Inc.</Footer>
</EAppShell>
```

## On a phone

Below 48rem the sidebar becomes a modal drawer, opened by the menu button with invoker commands. Escape, the backdrop, the close button and following a link close it, and the drawer is closed again after enhanced navigation.

## EAppShell parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The page content, rendered in &lt;main>. |
| `Classes` | `AppShellClasses` |  | Classes added to the theme's for this instance. |
| `Footer` | `RenderFragment` |  | Content below the page content, rendered in a &lt;footer> beside the sidebar. |
| `Header` | `RenderFragment` |  | The header bar's content, typically a brand link and actions. Its first and last children sit at opposite ends. |
| `Sidebar` | `RenderFragment` |  | Navigation, usually an ENavMenu. Shown beside the content once the shell is 48rem wide, and as a drawer below that. |
| `SidebarWidth` | `string` |  | A CSS width for the sidebar and the drawer, e.g. 18rem; 16rem if unset. Setting it renders a style attribute, which a strict Content-Security-Policy has to allow. |
| `Sticky` | `bool` |  | Keeps the header at the top of the window while the page scrolls. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
