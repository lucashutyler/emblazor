using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Tests;

public sealed class TreeViewTests : EmblazorTestContext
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

    private ValueTask<IEnumerable<Node>> LoadChildren(ETreeChildrenRequest request)
    {
        _providerCalls++;
        IEnumerable<Node> children = (int)request.Key == 4 ? [new(41, "Linus"), new(42, "Radia")] : [];
        return ValueTask.FromResult(children);
    }

    private IRenderedComponent<ETreeView<Node>> RenderOrg(Action<ComponentParameterCollectionBuilder<ETreeView<Node>>>? configure = null) =>
        Render<ETreeView<Node>>(p =>
        {
            p.Add(t => t.Items, Org)
                .Add(t => t.ChildrenOf, n => n.Children)
                .Add(t => t.ItemText, n => n.Name)
                .Add(t => t.ItemKey, n => n.Id);
            configure?.Invoke(p);
        });

    private static IElement Item(IRenderedComponent<ETreeView<Node>> tree, int key) => tree.Find($"li[data-e-key='{key}']");

    [Fact]
    public void Renders_plain_nested_lists_that_record_their_levels()
    {
        var tree = RenderOrg();

        var root = tree.Find("ul[data-e=tree]");
        Assert.Equal(["1", "2", "3", "4"], root.Children.Select(li => li.GetAttribute("data-e-key")!));
        Assert.Empty(root.QuerySelectorAll("[role], [aria-level], [aria-expanded], [aria-selected]"));
        Assert.False(root.HasAttribute("role"));
        Assert.Equal("1", Item(tree, 1).GetAttribute("data-e-level"));
        Assert.Equal("2", Item(tree, 12).GetAttribute("data-e-level"));
        Assert.Equal("3", Item(tree, 121).GetAttribute("data-e-level"));
        Assert.True(Item(tree, 12).ParentElement!.HasAttribute("data-e-group"));
        Assert.Equal("Intern", Item(tree, 121).TextContent.Trim());
    }

    [Fact]
    public void Branches_are_details_elements_and_leaves_are_not()
    {
        var tree = RenderOrg(p => p.Add(t => t.IsExpanded, n => n.Id == 1));

        Assert.True(Item(tree, 1).QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.False(Item(tree, 2).QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.Null(Item(tree, 3).QuerySelector("details"));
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
        Assert.True(support.HasAttribute("data-e-lazy"));
        var link = support.QuerySelector("ul[data-e-group][data-e-placeholder] a[data-e-load]")!;
        Assert.EndsWith("?open=4", link.GetAttribute("href"));
        Assert.Equal(0, _providerCalls);
        Assert.False(Item(tree, 3).HasAttribute("data-e-lazy"));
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
        Assert.True(support.QuerySelector(":scope > details")!.HasAttribute("open"));
        Assert.Empty(tree.FindAll("[data-e-placeholder]"));
        Assert.Equal("2", Item(tree, 42).GetAttribute("data-e-level"));
    }

    [Fact]
    public void Multiple_selection_renders_checkboxes_tied_to_the_action_form()
    {
        var tree = RenderOrg(p => p
            .Add(t => t.SelectionMode, ESelectionMode.Multiple)
            .Add(t => t.IsSelected, n => n.Id == 11)
            .Add(t => t.OnSelectionChanged, (TreeSelection _) => { }));

        Assert.Equal("multiple", tree.Find("ul[data-e=tree]").GetAttribute("data-e-selection"));
        Assert.True(Item(tree, 11).QuerySelector("[data-e-row]")!.HasAttribute("data-selected"));
        var input = Item(tree, 11).QuerySelector("input[data-e-select]")!;
        Assert.Equal("checkbox", input.GetAttribute("type"));
        Assert.Equal("e.selected", input.GetAttribute("name"));
        Assert.Equal("11", input.GetAttribute("value"));
        Assert.True(input.HasAttribute("checked"));
        Assert.Equal("etree-form", input.GetAttribute("form"));
        Assert.Null(input.Closest("summary"));
        Assert.Equal(input.Id, Item(tree, 11).QuerySelector("label[data-e-label]")!.GetAttribute("for"));
        Assert.NotNull(tree.Find("form#etree-form"));
        Assert.Contains("Save selection", tree.Markup);
    }

    [Fact]
    public void Single_selection_renders_radio_buttons()
    {
        var tree = RenderOrg(p => p.Add(t => t.SelectionMode, ESelectionMode.Single));

        Assert.Equal("single", tree.Find("ul[data-e=tree]").GetAttribute("data-e-selection"));
        Assert.All(tree.FindAll("input[data-e-select]"), input => Assert.Equal("radio", input.GetAttribute("type")));
        Assert.Empty(tree.FindAll("form"));
    }

    [Fact]
    public void A_tree_without_actions_renders_no_form()
    {
        var tree = RenderOrg();

        Assert.Empty(tree.FindAll("form"));
        Assert.Null(tree.Find("ul[data-e=tree]").GetAttribute("data-e-action-form"));
    }

    [Fact]
    public void Lazy_loading_and_selection_need_a_key()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<ETreeView<Node>>(p => p
            .Add(t => t.Items, Org)
            .Add(t => t.SelectionMode, ESelectionMode.Single)));

        Assert.Contains("Key", error.Message);
    }

    [Fact]
    public void HasChildren_needs_a_provider()
    {
        Assert.Throws<InvalidOperationException>(() => RenderOrg(p => p.Add(t => t.HasChildren, n => n.Lazy)));
    }
}
