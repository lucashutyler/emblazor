# Tabs

Accessible tabs that are links first: each tab points at ?tab=name and the server shows its panel. With JavaScript, switching is instant and the URL follows along.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/tabs) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/TabsDemo.razor)

## Tabs

Click a tab or use the arrow keys, Home and End. The URL changes in place, so a reload or a shared link opens the same tab. Without JavaScript the tabs are plain links.

```razor
<ETabs AriaLabel="Account">
    <ETab Title="Profile" Name="profile">
        <p>Your name, photo and the way others see you.</p>
    </ETab>
    <ETab Title="Billing" Name="billing">
        <p>Your plan renews on the first of every month.</p>
    </ETab>
    <ETab Title="Notifications" Name="notifications">
        <p>Choose which emails you get and how often.</p>
    </ETab>
    <ETab Title="Danger zone" Name="danger" Disabled>
        <p>Only owners can delete the account.</p>
    </ETab>
</ETabs>
```

## Several on one page

Name prefixes the URL key (?project.tab=activity), so each set of tabs keeps its own state. Server actions inside any panel keep working, because every panel is rendered.

```razor
<ETabs Name="project" AriaLabel="Project">
    <ETab Title="Overview" Name="overview">
        <p>Emblazor is on track for the next release.</p>
    </ETab>
    <ETab Title="Activity" Name="activity">
        <div class="demo-row">
            <EButton Name="refresh-activity" OnClick="RefreshActivity" Variant="ButtonVariant.Outline">Refresh activity</EButton>
        </div>
    </ETab>
    <ETab Title="Settings" Name="settings">
        <p>Visibility, members and integrations.</p>
    </ETab>
</ETabs>
```

## ETabs parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the tab list for assistive technology, when nothing on the page labels it already. |
| `ChildContent` | `RenderFragment` |  | The ETab children. |
| `Classes` | `TabsClasses` |  | Classes added to the theme's for this instance. |
| `Name` | `string` |  | Identifies the tabs on the page and prefixes the URL key (?name.tab=). Required when a page has more than one ETabs. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## ETab parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Name` (required) | `string` |  | Identifies the tab in the URL, e.g. ?tab=billing. Letters, digits, '-' and '_'. |
| `Title` (required) | `string` |  | The tab's label. |
| `ChildContent` | `RenderFragment` |  | The panel's content. |
| `Disabled` | `bool` |  | Shows the tab but doesn't let anyone select it. |
