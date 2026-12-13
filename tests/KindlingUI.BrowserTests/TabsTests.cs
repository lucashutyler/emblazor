namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class TabsTests(SampleServer server)
{
    private const string Account = "[data-k=tabs][data-k-query-key='tab']";
    private const string Project = "[data-k=tabs][data-k-query-key='project.tab']";

    private static ILocator Tab(IPage page, string tabs, string name) => page.Locator($"{tabs} [role=tab][data-k-tab='{name}']");

    private static ILocator Panel(IPage page, string tabs, string name) => page.Locator($"{tabs} [role=tabpanel]#{(tabs == Project ? "ktabs-project" : "ktabs")}-panel-{name}");

    [Fact]
    public async Task Clicking_a_tab_switches_panels_in_the_browser_and_updates_the_url()
    {
        var page = await server.OpenAsync("/components/tabs");
        var requests = 0;
        page.Request += (_, _) => requests++;

        await Tab(page, Account, "billing").ClickAsync();

        await Assertions.Expect(Panel(page, Account, "billing")).ToBeVisibleAsync();
        await Assertions.Expect(Panel(page, Account, "profile")).ToBeHiddenAsync();
        await Assertions.Expect(Tab(page, Account, "billing")).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(Tab(page, Account, "profile")).ToHaveAttributeAsync("aria-selected", "false");
        Assert.EndsWith("/components/tabs?tab=billing", page.Url);

        await Tab(page, Account, "profile").ClickAsync();
        Assert.EndsWith("/components/tabs", page.Url);
        Assert.Equal(0, requests);
    }

    [Fact]
    public async Task Arrow_keys_home_and_end_move_the_selection_and_skip_disabled_tabs()
    {
        var page = await server.OpenAsync("/components/tabs");
        await Tab(page, Account, "profile").FocusAsync();

        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Tab(page, Account, "billing")).ToBeFocusedAsync();
        await Assertions.Expect(Panel(page, Account, "billing")).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Tab(page, Account, "profile")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("End");
        await Assertions.Expect(Tab(page, Account, "notifications")).ToBeFocusedAsync();
        await Assertions.Expect(Tab(page, Account, "notifications")).ToHaveAttributeAsync("aria-selected", "true");
        Assert.EndsWith("?tab=notifications", page.Url);

        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("Home");
        await Assertions.Expect(Tab(page, Account, "profile")).ToBeFocusedAsync();

        var tabStops = await page.Locator($"{Account} [role=tab]").EvaluateAllAsync<int[]>("tabs => tabs.map(t => t.tabIndex)");
        Assert.Equal([0, -1, -1, -1], tabStops);
    }

    [Fact]
    public async Task Tab_moves_from_the_selected_tab_into_its_panel()
    {
        var page = await server.OpenAsync("/components/tabs?tab=billing");

        await Tab(page, Account, "billing").FocusAsync();
        await page.Keyboard.PressAsync("Tab");

        await Assertions.Expect(Panel(page, Account, "billing")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task The_url_selects_the_tab_on_load_and_each_named_set_keeps_its_own_key()
    {
        var page = await server.OpenAsync("/components/tabs?tab=notifications");
        await Assertions.Expect(Panel(page, Account, "notifications")).ToBeVisibleAsync();

        await Tab(page, Project, "settings").ClickAsync();

        await Assertions.Expect(Panel(page, Project, "settings")).ToBeVisibleAsync();
        Assert.Contains("tab=notifications", page.Url);
        Assert.Contains("project.tab=settings", page.Url);
        await page.ReloadAsync();
        await Assertions.Expect(Tab(page, Project, "settings")).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(Tab(page, Account, "notifications")).ToHaveAttributeAsync("aria-selected", "true");
    }

    [Fact]
    public async Task Without_javascript_tabs_are_links_and_the_server_shows_the_chosen_panel()
    {
        var context = await server.Browser!.NewContextAsync(new() { BaseURL = server.BaseAddress.ToString(), JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/components/tabs");

        await Tab(page, Account, "billing").ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"/components/tabs\?tab=billing$"));
        await Assertions.Expect(Panel(page, Account, "billing")).ToBeVisibleAsync();
        await Assertions.Expect(Panel(page, Account, "profile")).ToBeHiddenAsync();
        await context.CloseAsync();
    }

    [Fact]
    public async Task Server_actions_in_a_panel_that_started_hidden_still_run()
    {
        var page = await server.OpenAsync("/components/tabs");

        await Tab(page, Project, "activity").ClickAsync();
        await Panel(page, Project, "activity").GetByRole(AriaRole.Button, new() { Name = "Refresh activity" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("Activity refreshed on the server.");
        Assert.Empty(server.ErrorsOn(page));
    }
}
