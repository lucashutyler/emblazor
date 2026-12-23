namespace Emblazor.BrowserTests;

/// <summary>Enhanced navigation renders the page again over the old one; components have to come through it working.</summary>
[Collection(nameof(SampleServer))]
public sealed class EnhancedNavigationTests(SampleServer server)
{
    private static Task SamePageAsync(IPage page) =>
        page.EnhancedNavigateAsync(new Uri(page.Url).AbsolutePath + "?again=1");

    private static ILocator Dismiss(IPage page) => page.Locator("[data-e=alert] [data-e-dismiss]");

    [Fact]
    public async Task Alerts_and_tooltips_work_after_the_same_page_is_loaded_again()
    {
        var page = await server.OpenAsync("/probe/overlays");

        await SamePageAsync(page);

        var tooltip = page.Locator("[role=tooltip]");
        await Assertions.Expect(tooltip).ToHaveAttributeAsync("popover", "manual");
        await page.Locator("#copy").HoverAsync();
        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Dismiss(page).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e=alert]")).ToHaveCountAsync(0);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_chart_keeps_its_legend_buttons_and_focusable_marks()
    {
        var page = await server.OpenAsync("/components/chart");
        var buttons = page.Locator("[data-e-legend-item][role=button]");
        var tabStops = page.Locator("[data-e-mark][tabindex='0']");
        var before = (await buttons.CountAsync(), await tabStops.CountAsync());

        await SamePageAsync(page);

        Assert.NotEqual(0, before.Item1);
        await Assertions.Expect(buttons).ToHaveCountAsync(before.Item1);
        await Assertions.Expect(tabStops).ToHaveCountAsync(before.Item2);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_form_still_shows_its_own_validation_messages()
    {
        var page = await server.OpenAsync("/probe/form");

        await SamePageAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign up" }).ClickAsync();

        Assert.True(await page.Locator("form[data-e=form]").EvaluateAsync<bool>("form => form.noValidate"));
        await Assertions.Expect(page.Locator("[data-e-error-for='Input.Name']")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task An_open_dialog_closes_without_leaving_the_page_inert()
    {
        var page = await server.OpenAsync("/probe/dialog-error");
        var open = page.GetByRole(AriaRole.Button, new() { Name = "Open" });
        await open.ClickAsync();
        var dialog = page.Locator("dialog[data-e=dialog]");
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await SamePageAsync(page);

        Assert.False(await dialog.EvaluateAsync<bool>("dialog => dialog.matches(':modal')"));
        await open.ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Components_in_a_layout_that_stays_across_pages_keep_working()
    {
        var page = await server.OpenAsync("/probe/lasting/one");

        await page.GetByRole(AriaRole.Link, new() { Name = "Two" }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Two" })).ToBeVisibleAsync();
        await page.EvaluateAsync("() => globalThis.__emblazor.ready()");

        await page.Locator("#lasting-anchor").HoverAsync();
        await Assertions.Expect(page.Locator("[role=tooltip]")).ToBeVisibleAsync();
        await Dismiss(page).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e=alert]")).ToHaveCountAsync(0);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Components_work_on_a_page_reached_from_one_that_had_none()
    {
        var page = await server.OpenAsync("/probe/plain");
        await Assertions.Expect(page.Locator("[data-e]")).ToHaveCountAsync(0);
        await page.EvaluateAsync("() => { window.sameDocument = true; }");

        await page.GetByRole(AriaRole.Link, new() { Name = "Overlays" }).ClickAsync();

        await Assertions.Expect(Dismiss(page)).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Design" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Removed Design");
        Assert.True(await page.EvaluateAsync<bool>("() => window.sameDocument === true"));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Setting_components_up_again_does_not_double_what_they_do()
    {
        var page = await server.OpenAsync("/probe");
        var posts = 0;
        page.Request += (_, request) => posts += request.Method == "POST" ? 1 : 0;

        await page.EvaluateAsync("() => { globalThis.__emblazor.scan(); globalThis.__emblazor.scan(); }");
        await SamePageAsync(page);
        await SamePageAsync(page);
        await page.GetByRole(AriaRole.Button, new() { Name = "Say hello" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Hello from the server");
        await page.SettleAsync();
        Assert.Equal(1, posts);
    }

    [Fact]
    public async Task Components_in_a_row_rendered_again_by_the_server_are_set_up()
    {
        var page = await server.OpenAsync("/probe/swaps");
        var row = page.Locator("[data-e-id='egrid-swaps'] tr[data-e-key='1']");
        var name = row.Locator("td[data-e-col='Name']");

        await row.Locator("td[data-e-col='Active']").DblClickAsync(new() { Position = new() { X = 2, Y = 2 } });
        await row.Locator("input[type=checkbox]").ClickAsync();
        await Assertions.Expect(row.Locator("td[data-state='saved']")).ToHaveCountAsync(1);
        await page.EvaluateAsync("() => globalThis.__emblazor.ready()");

        await Assertions.Expect(row.Locator("[role=tooltip]")).ToHaveAttributeAsync("popover", "manual");
        await row.GetByRole(AriaRole.Button).HoverAsync();
        await Assertions.Expect(row.Locator("[role=tooltip]")).ToBeVisibleAsync();
        await Assertions.Expect(name).ToBeVisibleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Components_in_lazily_loaded_tree_children_are_set_up()
    {
        var page = await server.OpenAsync("/probe/swaps");
        var guides = page.Locator("[data-e-id='etree-lazy'] li[data-e-key='Guides']");

        await guides.FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");

        var child = page.Locator("[data-e-id='etree-lazy'] li[data-e-key='Install']");
        await Assertions.Expect(child.Locator("[role=tooltip]")).ToHaveAttributeAsync("popover", "manual");
        await child.GetByRole(AriaRole.Link).HoverAsync();
        await Assertions.Expect(child.Locator("[role=tooltip]")).ToBeVisibleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }
}
