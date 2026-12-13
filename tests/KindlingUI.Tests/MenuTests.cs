using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class MenuTests : KindlingTestContext
{
    [Fact]
    public void The_trigger_opens_the_menu_popover_without_javascript()
    {
        var menu = Render<FileMenu>();

        var trigger = menu.Find("[data-k-menu-trigger]");
        var content = menu.Find("[role=menu]");
        Assert.Equal("button", trigger.GetAttribute("type"));
        Assert.Equal(content.Id, trigger.GetAttribute("popovertarget"));
        Assert.Equal(content.Id, trigger.GetAttribute("aria-controls"));
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.True(content.HasAttribute("popover"));
        Assert.Equal(trigger.Id, content.GetAttribute("aria-labelledby"));
        Assert.Equal("File", trigger.TextContent.Trim());
        Assert.NotNull(trigger.QuerySelector("svg[aria-hidden=true]"));
    }

    [Fact]
    public void The_expanded_state_is_left_to_the_browser_until_the_runtime_takes_over()
    {
        var menu = Render<FileMenu>();

        Assert.False(menu.Find("[data-k-menu-trigger]").HasAttribute("aria-expanded"));
    }

    [Fact]
    public void Link_items_are_plain_links()
    {
        var menu = Render<FileMenu>();

        var open = menu.Find("a[role=menuitem]");
        Assert.Equal("/open", open.GetAttribute("href"));
        Assert.Equal("Open", open.TextContent);
    }

    [Fact]
    public void Action_items_submit_the_one_menu_form_with_their_name()
    {
        var menu = Render<FileMenu>();

        var form = Assert.Single(menu.FindAll("form"));
        Assert.Equal("kmenu-file-form", form.Id);
        var archive = menu.Find("button[value=archive]");
        Assert.Equal("submit", archive.GetAttribute("type"));
        Assert.Equal("menuitem", archive.GetAttribute("role"));
        Assert.Equal("kmenu-file-form", archive.GetAttribute("form"));
        Assert.Equal("k.item", archive.GetAttribute("name"));
        Assert.Equal("kmenu-file-form", menu.Find("button[value=delete]").GetAttribute("form"));
    }

    [Fact]
    public void Disabled_items_cannot_be_used_without_javascript_either()
    {
        var menu = Render<FileMenu>();

        var share = menu.Find("a[role=menuitem][aria-disabled=true]");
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
        Assert.Equal("Delete the file?", delete.GetAttribute("data-k-confirm"));
        Assert.Equal("delete", delete.GetAttribute("data-k-menu-action"));
        Assert.False(menu.Find("button[value=archive]").HasAttribute("data-variant"));
    }

    [Fact]
    public void Labels_and_dividers_take_their_menu_roles()
    {
        var menu = Render<FileMenu>();

        Assert.Equal("Document", menu.Find("[role=menu] > [role=none]").TextContent);
        Assert.Single(menu.FindAll("[role=menu] > [role=separator]"));
    }

    [Fact]
    public void The_menu_classes_style_the_trigger_and_every_part()
    {
        using var context = new KindlingTestContext(KindlingThemes.Bootstrap);

        var menu = context.Render<FileMenu>(p => p.Add(m => m.Classes, new MenuClasses { Item = "px-4" }));

        Assert.Contains("btn-outline-secondary", menu.Find("[data-k-menu-trigger]").ClassList);
        Assert.Contains("dropdown-menu", menu.Find("[role=menu]").ClassList);
        Assert.All(menu.FindAll("[role=menuitem]"), item =>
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
        var menu = Render<KMenu>(p => p
            .Add(m => m.Trigger, "⋮")
            .Add(m => m.AriaLabel, "More actions")
            .Add(m => m.Variant, ButtonVariant.Ghost)
            .Add(m => m.Size, ButtonSize.Small));

        var trigger = menu.Find("[data-k-menu-trigger]");
        Assert.Equal("⋮", trigger.TextContent.Trim());
        Assert.Equal("More actions", trigger.GetAttribute("aria-label"));
        Assert.Null(trigger.QuerySelector("svg"));
        Assert.Contains("k-btn--ghost", trigger.ClassList);
        Assert.Contains("k-btn--sm", trigger.ClassList);
    }

    [Fact]
    public void Menus_of_links_claim_no_form_name()
    {
        var page = Render<TwoMenus>();

        Assert.Empty(page.FindAll("form"));
        Assert.Equal(2, page.FindAll("[role=menu]").Count);
    }

    [Fact]
    public void Two_unnamed_menus_with_actions_are_a_clear_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<TwoMenus>(p => p.Add(m => m.WithActions, true)));

        Assert.Contains("Set a unique Name on each KMenu", error.Message);
    }

    [Fact]
    public void A_menu_needs_text_or_a_trigger()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KMenu>());
    }

    [Fact]
    public void An_action_item_needs_a_name()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KMenu>(p => p
            .Add(m => m.Text, "Menu")
            .AddChildContent<KMenuItem>(i => i.Add(x => x.OnClick, () => { }).AddChildContent("Run"))));
    }

    [Fact]
    public void Item_names_are_unique_within_a_menu()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KMenu>(p => p
            .Add(m => m.Text, "Menu")
            .AddChildContent<KMenuItem>(i => i.Add(x => x.Name, "run").Add(x => x.OnClick, () => { }))
            .AddChildContent<KMenuItem>(i => i.Add(x => x.Name, "run").Add(x => x.OnClick, () => { }))));
    }

    [Fact]
    public void An_item_needs_its_menu()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KMenuItem>(p => p.Add(i => i.Href, "/a")));
    }
}
