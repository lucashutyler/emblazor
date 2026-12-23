using Emblazor.Tests.Fixtures;

namespace Emblazor.Tests;

public sealed class MenuTests : EmblazorTestContext
{
    [Fact]
    public void The_trigger_opens_the_menu_popover_without_javascript()
    {
        var menu = Render<FileMenu>();

        var trigger = menu.Find("[data-e-menu-trigger]");
        var content = menu.Find("[data-e-menu-content]");
        Assert.Equal("button", trigger.GetAttribute("type"));
        Assert.Equal(content.Id, trigger.GetAttribute("popovertarget"));
        Assert.Equal(content.Id, trigger.GetAttribute("aria-controls"));
        Assert.False(trigger.HasAttribute("aria-haspopup"));
        Assert.Equal("group", content.GetAttribute("role"));
        Assert.True(content.HasAttribute("popover"));
        Assert.Equal(trigger.Id, content.GetAttribute("aria-labelledby"));
        Assert.Equal("File", trigger.TextContent.Trim());
        Assert.NotNull(trigger.QuerySelector("svg[aria-hidden=true]"));
    }

    [Fact]
    public void The_expanded_state_is_left_to_the_browser_until_the_runtime_takes_over()
    {
        var menu = Render<FileMenu>();

        Assert.False(menu.Find("[data-e-menu-trigger]").HasAttribute("aria-expanded"));
    }

    [Fact]
    public void Link_items_are_plain_links()
    {
        var menu = Render<FileMenu>();

        var open = menu.Find("a[data-e-menu-item]");
        Assert.Equal("/open", open.GetAttribute("href"));
        Assert.Equal("Open", open.TextContent);
    }

    [Fact]
    public void Action_items_submit_the_one_menu_form_with_their_name()
    {
        var menu = Render<FileMenu>();

        var form = Assert.Single(menu.FindAll("form"));
        Assert.Equal("emenu-file-form", form.Id);
        var archive = menu.Find("button[value=archive]");
        Assert.Equal("submit", archive.GetAttribute("type"));
        Assert.False(archive.HasAttribute("role"));
        Assert.Equal("emenu-file-form", archive.GetAttribute("form"));
        Assert.Equal("e.item", archive.GetAttribute("name"));
        Assert.Equal("emenu-file-form", menu.Find("button[value=delete]").GetAttribute("form"));
    }

    [Fact]
    public void Disabled_items_cannot_be_used_without_javascript_either()
    {
        var menu = Render<FileMenu>();

        var share = menu.Find("a[data-e-menu-item][role=link][aria-disabled=true]");
        Assert.Null(share.GetAttribute("href"));
        var locked = menu.Find("button[value=lock]");
        Assert.True(locked.HasAttribute("disabled"));
        Assert.Equal("true", locked.GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Danger_and_confirmation_are_exposed_as_data_attributes()
    {
        var menu = Render<FileMenu>();

        var delete = menu.Find("button[value=delete]");
        Assert.Equal("danger", delete.GetAttribute("data-variant"));
        Assert.Equal("Delete the file?", delete.GetAttribute("data-e-confirm"));
        Assert.Equal("delete", delete.GetAttribute("data-e-menu-action"));
        Assert.False(menu.Find("button[value=archive]").HasAttribute("data-variant"));
    }

    [Fact]
    public void Labels_and_dividers_take_their_menu_roles()
    {
        var menu = Render<FileMenu>();

        Assert.Equal("Document", menu.Find("[data-e-menu-content] > [role=none]").TextContent);
        Assert.Single(menu.FindAll("[data-e-menu-content] > [role=separator]"));
    }

    [Fact]
    public void The_menu_classes_style_the_trigger_and_every_part()
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var menu = context.Render<FileMenu>(p => p.Add(m => m.Classes, new MenuClasses { Item = "px-4" }));

        Assert.Contains("btn-outline-secondary", menu.Find("[data-e-menu-trigger]").ClassList);
        Assert.Contains("dropdown-menu", menu.Find("[data-e-menu-content]").ClassList);
        Assert.All(menu.FindAll("[data-e-menu-item]"), item =>
        {
            Assert.Contains("dropdown-item", item.ClassList);
            Assert.Contains("px-4", item.ClassList);
        });
        Assert.Contains("dropdown-header", menu.Find("[role=none]").ClassList);
        Assert.Contains("dropdown-divider", menu.Find("[role=separator]").ClassList);
    }

    [Fact]
    public void A_custom_trigger_replaces_the_text_and_can_be_named()
    {
        var menu = Render<EMenu>(p => p
            .Add(m => m.Trigger, "⋮")
            .Add(m => m.AriaLabel, "More actions")
            .Add(m => m.Variant, ButtonVariant.Ghost)
            .Add(m => m.Size, ESize.Small));

        var trigger = menu.Find("[data-e-menu-trigger]");
        Assert.Equal("⋮", trigger.TextContent.Trim());
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));
        Assert.Null(trigger.QuerySelector("svg"));
        Assert.Contains("e-btn--ghost", trigger.ClassList);
        Assert.Contains("e-btn--sm", trigger.ClassList);
    }

    [Fact]
    public void Menus_of_links_claim_no_form_name()
    {
        var page = Render<TwoMenus>();

        Assert.Empty(page.FindAll("form"));
        Assert.Equal(2, page.FindAll("[data-e-menu-content]").Count);
    }

    [Fact]
    public void Two_unnamed_menus_with_actions_are_a_clear_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<TwoMenus>(p => p.Add(m => m.WithActions, true)));

        Assert.Contains("Set a unique Name on each EMenu", error.Message);
    }

    [Fact]
    public void A_menu_needs_text_or_a_trigger()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EMenu>());
    }

    [Fact]
    public void An_action_item_needs_a_name()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EMenu>(p => p
            .Add(m => m.Label, "Menu")
            .AddChildContent<EMenuItem>(i => i.Add(x => x.OnClick, () => { }).AddChildContent("Run"))));
    }

    [Fact]
    public void Item_names_are_unique_within_a_menu()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EMenu>(p => p
            .Add(m => m.Label, "Menu")
            .AddChildContent<EMenuItem>(i => i.Add(x => x.Name, "run").Add(x => x.OnClick, () => { }))
            .AddChildContent<EMenuItem>(i => i.Add(x => x.Name, "run").Add(x => x.OnClick, () => { }))));
    }

    [Fact]
    public void An_item_needs_its_menu()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EMenuItem>(p => p.Add(i => i.Href, "/a")));
    }
}
