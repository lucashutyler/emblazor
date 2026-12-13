using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;

namespace KindlingUI.Tests;

public sealed class TreeViewTests : KindlingTestContext
{
    private sealed record Node(int Id, string Name, Node[]? Children = null, bool Lazy = false);

    private static readonly Node[] Org =
    [
        new(1, "Engineering", [new(11, "Ada"), new(12, "Alan", [new(121, "Intern")])]),
        new(2, "Design", [new(21, "Grace")]),
        new(3, "Sales"),
        new(4, "Support", Lazy: true),
    ];

    private int _providerCalls;

    private ValueTask<IEnumerable<Node>> LoadChildren(KTreeChildrenRequest request)
    {
        _providerCalls++;
        IEnumerable<Node> children = (int)request.Key == 4 ? [new(41, "Linus"), new(42, "Radia")] : [];
        return ValueTask.FromResult(children);
    }

    private IRenderedComponent<KTreeView<Node>> RenderOrg(Action<ComponentParameterCollectionBuilder<KTreeView<Node>>>? configure = null) =>
        Render<KTreeView<Node>>(p =>
        {
            p.Add(t => t.Items, Org)
                .Add(t => t.ChildrenOf, n => n.Children)
                .Add(t => t.ItemText, n => n.Name)
                .Add(t => t.Key, n => n.Id);
            configure?.Invoke(p);
        });

    private static IElement Item(IRenderedComponent<KTreeView<Node>> tree, int key) => tree.Find($"li[data-k-key='{key}']");

    [Fact]
    public void Renders_nested_lists_with_tree_roles_and_levels()
    {
        var tree = RenderOrg();

        var root = tree.Find("ul[role=tree]");
        Assert.Equal(["1", "2", "3", "4"], root.Children.Select(li => li.GetAttribute("data-k-key")!));
        Assert.All(root.Children, li => Assert.Equal("treeitem", li.GetAttribute("role")));
        Assert.Equal("1", Item(tree, 1).GetAttribute("aria-level"));
        Assert.Equal("2", Item(tree, 12).GetAttribute("aria-level"));
        Assert.Equal("3", Item(tree, 121).GetAttribute("aria-level"));
        Assert.Equal("group", Item(tree, 12).ParentElement!.GetAttribute("role"));
        Assert.Equal("Intern", Item(tree, 121).TextContent.Trim());
    }

    [Fact]
    public void Branches_are_details_elements_and_leaves_have_no_expanded_state()
    {
        var tree = RenderOrg(p => p.Add(t => t.IsExpanded, n => n.Id == 1));

        var engineering = Item(tree, 1);
        Assert.Equal("true", engineering.GetAttribute("aria-expanded"));
        Assert.True(engineering.QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.Equal("false", Item(tree, 2).GetAttribute("aria-expanded"));
        Assert.False(Item(tree, 2).QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.Null(Item(tree, 3).GetAttribute("aria-expanded"));
        Assert.Null(Item(tree, 3).QuerySelector("details"));
        Assert.Null(Item(tree, 3).GetAttribute("aria-selected"));
    }

    [Fact]
    public void Templates_render_each_node()
    {
        var tree = RenderOrg(p => p.Add(t => t.ChildContent, node => $"<b class=\"name\">{node.Name}</b>"));

        Assert.Equal("Grace", Item(tree, 21).QuerySelector("b.name")!.TextContent);
    }

    [Fact]
    public void Unloaded_children_render_a_link_that_opens_the_node_without_javascript()
    {
        var tree = RenderOrg(p => p.Add(t => t.HasChildren, n => n.Lazy).Add(t => t.ChildrenProvider, LoadChildren));

        var support = Item(tree, 4);
        Assert.True(support.HasAttribute("data-k-lazy"));
        Assert.Equal("false", support.GetAttribute("aria-expanded"));
        var link = support.QuerySelector("ul[role=group][data-k-placeholder] a[data-k-load]")!;
        Assert.EndsWith("?open=4", link.GetAttribute("href"));
        Assert.Equal(0, _providerCalls);
        Assert.False(Item(tree, 3).HasAttribute("data-k-lazy"));
    }

    [Fact]
    public void Nodes_opened_in_the_url_load_their_children_on_the_server()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/org?team.open=4&team.open=2");

        var tree = RenderOrg(p => p
            .Add(t => t.Name, "team")
            .Add(t => t.HasChildren, n => n.Lazy)
            .Add(t => t.ChildrenProvider, LoadChildren));

        var support = Item(tree, 4);
        Assert.Equal(1, _providerCalls);
        Assert.Equal("true", support.GetAttribute("aria-expanded"));
        Assert.True(support.QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.Empty(tree.FindAll("[data-k-placeholder]"));
        Assert.Equal("2", Item(tree, 42).GetAttribute("aria-level"));
    }

    [Fact]
    public void Multiple_selection_renders_checkboxes_tied_to_the_action_form()
    {
        var tree = RenderOrg(p => p
            .Add(t => t.SelectionMode, TreeSelectionMode.Multiple)
            .Add(t => t.IsSelected, n => n.Id == 11)
            .Add(t => t.OnSelectionChanged, (TreeSelection _) => { }));

        Assert.Equal("true", tree.Find("ul[role=tree]").GetAttribute("aria-multiselectable"));
        Assert.Equal("true", Item(tree, 11).GetAttribute("aria-selected"));
        Assert.Equal("false", Item(tree, 1).GetAttribute("aria-selected"));
        Assert.True(Item(tree, 11).QuerySelector("[data-k-row]")!.HasAttribute("data-selected"));
        var input = Item(tree, 11).QuerySelector("input[data-k-select]")!;
        Assert.Equal("checkbox", input.GetAttribute("type"));
        Assert.Equal("k.selected", input.GetAttribute("name"));
        Assert.Equal("11", input.GetAttribute("value"));
        Assert.True(input.HasAttribute("checked"));
        Assert.Equal("ktree-form", input.GetAttribute("form"));
        Assert.NotNull(tree.Find("form#ktree-form"));
        Assert.Contains("Save selection", tree.Markup);
    }

    [Fact]
    public void Single_selection_renders_radio_buttons()
    {
        var tree = RenderOrg(p => p.Add(t => t.SelectionMode, TreeSelectionMode.Single));

        Assert.Null(tree.Find("ul[role=tree]").GetAttribute("aria-multiselectable"));
        Assert.All(tree.FindAll("input[data-k-select]"), input => Assert.Equal("radio", input.GetAttribute("type")));
        Assert.Empty(tree.FindAll("form"));
    }

    [Fact]
    public void A_tree_without_actions_renders_no_form()
    {
        var tree = RenderOrg();

        Assert.Empty(tree.FindAll("form"));
        Assert.Null(tree.Find("ul[role=tree]").GetAttribute("data-k-action-form"));
    }

    [Fact]
    public void Lazy_loading_and_selection_need_a_key()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KTreeView<Node>>(p => p
            .Add(t => t.Items, Org)
            .Add(t => t.SelectionMode, TreeSelectionMode.Single)));

        Assert.Contains("Key", error.Message);
    }

    [Fact]
    public void HasChildren_needs_a_provider()
    {
        Assert.Throws<InvalidOperationException>(() => RenderOrg(p => p.Add(t => t.HasChildren, n => n.Lazy)));
    }
}
