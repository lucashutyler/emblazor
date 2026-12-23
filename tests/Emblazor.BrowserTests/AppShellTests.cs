namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class AppShellTests(SampleServer server)
{
    private const string Preview = "/components/app-shell/preview";
    private const string Drawer = "dialog[data-e-shell-sidebar]";
    private const string MenuButton = "[data-e-shell-menu]";

    private async Task<IPage> OpenNarrowAsync(string path = Preview)
    {
        var page = await server.OpenAsync(path);
        await page.SetViewportSizeAsync(390, 800);
        return page;
    }

    private static Task<bool> IsModalAsync(IPage page) => page.Locator(Drawer).EvaluateAsync<bool>("d => d.matches(':modal')");

    private static async Task OpenDrawerAsync(IPage page)
    {
        await page.Locator(MenuButton).ClickAsync();
        await Assertions.Expect(page.Locator(Drawer)).ToBeVisibleAsync();
        Assert.True(await IsModalAsync(page));
    }

    private static async Task ExpectDrawerClosedAsync(IPage page)
    {
        await Assertions.Expect(page.Locator(Drawer)).ToBeHiddenAsync();
        Assert.False(await IsModalAsync(page));
        Assert.False(await page.Locator(Drawer).EvaluateAsync<bool>("d => d.open"));
    }

    private static Task MarkDocumentAsync(IPage page) => page.EvaluateAsync("() => window.__sameDocument = true");

    private static Task<bool> IsSameDocumentAsync(IPage page) => page.EvaluateAsync<bool>("() => window.__sameDocument === true");

    [Fact]
    public async Task On_a_narrow_screen_the_menu_button_opens_the_drawer_and_escape_closes_it()
    {
        var page = await OpenNarrowAsync();
        await Assertions.Expect(page.Locator(Drawer)).ToBeHiddenAsync();

        await OpenDrawerAsync(page);
        await Assertions.Expect(page.GetByRole(AriaRole.Dialog, new() { Name = "Navigation" }).GetByRole(AriaRole.Link, new() { Name = "Inbox" })).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");

        await ExpectDrawerClosedAsync(page);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task The_backdrop_and_the_close_button_close_the_drawer()
    {
        var page = await OpenNarrowAsync();

        await OpenDrawerAsync(page);
        await page.Mouse.ClickAsync(380, 400);
        await ExpectDrawerClosedAsync(page);

        await OpenDrawerAsync(page);
        await page.Locator("[data-e-shell-close]").ClickAsync();
        await ExpectDrawerClosedAsync(page);
    }

    [Fact]
    public async Task Following_a_link_in_the_drawer_navigates_in_place_and_leaves_the_drawer_closed()
    {
        var page = await OpenNarrowAsync();
        await MarkDocumentAsync(page);

        await OpenDrawerAsync(page);
        await page.Locator($"{Drawer} a", new() { HasText = "Team" }).ClickAsync();

        await page.WaitForURLAsync($"**{Preview}/team");
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Team");
        await ExpectDrawerClosedAsync(page);
        Assert.True(await IsSameDocumentAsync(page));
        await OpenDrawerAsync(page);
        await Assertions.Expect(page.Locator($"{Drawer} a[aria-current='page']")).ToHaveTextAsync("Team");
    }

    [Fact]
    public async Task Enhanced_navigation_started_elsewhere_closes_an_open_drawer()
    {
        var page = await OpenNarrowAsync();
        await MarkDocumentAsync(page);
        await OpenDrawerAsync(page);

        await page.EvaluateAsync($"() => Blazor.navigateTo('{Preview}/settings')");

        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Settings");
        await ExpectDrawerClosedAsync(page);
        Assert.True(await IsSameDocumentAsync(page));
        await page.Locator("header a", new() { HasText = "Help" }).ClickAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Help");
    }

    [Fact]
    public async Task Growing_past_the_breakpoint_closes_the_drawer_and_shows_the_sidebar()
    {
        var page = await OpenNarrowAsync();
        await OpenDrawerAsync(page);

        await page.SetViewportSizeAsync(1280, 800);

        await Assertions.Expect(page.Locator(MenuButton)).ToBeHiddenAsync();
        await page.WaitForFunctionAsync($"() => !document.querySelector('{Drawer}').matches(':modal')");
        await Assertions.Expect(page.Locator(Drawer)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task On_a_wide_screen_the_sidebar_stays_beside_the_content_and_below_the_sticky_header()
    {
        var page = await server.OpenAsync(Preview);
        await page.SetViewportSizeAsync(1280, 600);

        await Assertions.Expect(page.Locator(MenuButton)).ToBeHiddenAsync();
        var inbox = page.GetByRole(AriaRole.Link, new() { Name = "Inbox" });
        await Assertions.Expect(inbox).ToBeVisibleAsync();
        Assert.False(await IsModalAsync(page));

        await page.Mouse.WheelAsync(0, 2000);
        await page.WaitForFunctionAsync("() => window.scrollY > 0");
        var header = await page.Locator("[data-e-shell-header]").BoundingBoxAsync();
        var sidebar = await page.Locator("[data-e-shell-sidebar-content]").BoundingBoxAsync();
        Assert.Equal(0, header!.Y, 1);
        Assert.Equal(header.Height, sidebar!.Y, 1);

        await inbox.ClickAsync();
        await page.WaitForURLAsync($"**{Preview}/inbox");
    }

    [Fact]
    public async Task Without_javascript_the_drawer_opens_and_closes_through_the_platform_alone()
    {
        var context = await server.NewContextAsync(new() { JavaScriptEnabled = false, ViewportSize = new() { Width = 390, Height = 800 } });
        var page = await context.NewPageAsync();
        await page.GotoAsync(Preview);

        await OpenDrawerAsync(page);
        await page.Keyboard.PressAsync("Escape");
        await ExpectDrawerClosedAsync(page);

        await OpenDrawerAsync(page);
        await page.Locator($"{Drawer} a", new() { HasText = "Inbox" }).ClickAsync();
        await page.WaitForURLAsync($"**{Preview}/inbox");
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Inbox");
        await ExpectDrawerClosedAsync(page);
        await context.CloseAsync();
    }

    [Fact]
    public async Task The_skip_link_appears_on_focus_and_moves_focus_to_the_main_content()
    {
        var page = await server.OpenAsync(Preview);

        // WebKit follows Safari, where Tab passes over links unless Option is held.
        await page.Keyboard.PressAsync(TestBrowser.Name == BrowserType.Webkit ? "Alt+Tab" : "Tab");
        var skip = page.Locator("[data-e-shell-skip]");
        await Assertions.Expect(skip).ToBeFocusedAsync();
        Assert.True((await skip.BoundingBoxAsync())!.Width > 50);

        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("main")).ToBeFocusedAsync();
    }
}
