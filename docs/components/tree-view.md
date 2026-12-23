# Tree view

Nested lists that open without JavaScript, with arrow-key navigation, typeahead, selection, and children loaded from the server on demand.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/tree-view) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/TreeViewDemo.razor)

## Basic

Branches are details elements, so they open and close without JavaScript. With it, focus the tree and use the arrow keys, Home, End, or type a name.

```razor
<ETreeView TItem="OrgNode" Name="org" Items="_chart" ChildrenOf="n => n.Children" ItemText="n => n.Name" AriaLabel="Organization"
           IsExpanded="n => n == _chart[0]" />
```

## Template

ChildContent renders each node. The template is any markup; the tree keeps the roles and keyboard behavior.

```razor
<ETreeView TItem="OrgNode" Name="directory" Items="_chart" ChildrenOf="n => n.Children">
    <span class="demo-tree-node">
        <strong>@context.Name</strong>
        @if (context.Detail is not null)
        {
            <small> · @context.Detail</small>
        }
    </span>
</ETreeView>
```

## Lazy loading and selection

Departments load their people from the server the first time they open, and the server renders only those children. Selection is reported to OnSelectionChanged; without JavaScript, open links and a Save button do the same with plain requests.

```razor
<ETreeView TItem="OrgNode" Name="team" Items="_departments" ItemKey="n => n.Id" ItemText="n => n.Name"
           HasChildren="n => n.IsDepartment" ChildrenProvider="LoadPeople"
           SelectionMode="ESelectionMode.Multiple" OnSelectionChanged="SelectionChanged" />
```

## Single selection

One node at a time, as radio buttons, with the starting selection from IsSelected.

```razor
<ETreeView TItem="OrgNode" Name="owner" Items="_chart" ChildrenOf="n => n.Children" ItemKey="n => n.Id" ItemText="n => n.Name"
           SelectionMode="ESelectionMode.Single" IsSelected="n => n.Id == _chart[0].Children![0].Id"
           IsExpanded="n => n == _chart[0]" OnSelectionChanged="OwnerChanged" />
```

## ETreeView parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the tree for assistive technology. |
| `ChildContent` | `RenderFragment<object>` |  | The node template. Defaults to ItemText. |
| `ChildrenOf` | `Func<object, IEnumerable<object>>` |  | A node's children, or null when they aren't loaded yet and HasChildren says there are some. |
| `ChildrenProvider` | `ETreeChildrenProvider<object>` |  | Loads a node's children on the server, by the node's key, when someone first opens it. |
| `Classes` | `TreeViewClasses` |  | Classes added to the theme's, per slot. |
| `HasChildren` | `Func<object, bool>` |  | Whether a node whose children aren't loaded has any. Those nodes load them through ChildrenProvider. |
| `IsExpanded` | `Func<object, bool>` |  | Which nodes start open. |
| `IsSelected` | `Func<object, bool>` |  | Which nodes start selected. |
| `ItemKey` | `Expression<Func<object, object>>` |  | Identifies a node, e.g. n => n.Id. Required for lazy loading and selection. |
| `ItemText` | `Func<object, string>` |  | A node's text when there's no template. Defaults to ToString(). |
| `Items` | `IEnumerable<object>` |  | The root nodes. Never enumerated while the tree answers a server action. |
| `Name` | `string` |  | Identifies the tree on the page and prefixes its URL state. Required when a page has more than one tree with server actions. |
| `OnSelectionChanged` | `EventCallback<TreeSelection>` |  | Runs with the keys of every selected node the page has loaded whenever the selection changes. |
| `SelectionMode` | `ESelectionMode` | `ESelectionMode.None` | Adds a checkbox (Multiple) or radio button (Single) to every node. Selection is reported through OnSelectionChanged. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
