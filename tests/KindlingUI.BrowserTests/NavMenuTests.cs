namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class NavMenuTests(SampleServer server)
{
    private const string Preview = "/components/app-shell/preview";

    private static ILocator Link(IPage page, string text) => page.Locator("[data-k-nav] a", new() { HasText = text });

    private static ILocator Group(IPage page, string title) =>
        page.Locator("[data-k-nav-group]", new() { Has = page.Locator("summary", new() { HasText = title }) });

    [Fact]
    public async Task The_current_link_and_group_follow_enhanced_navigation()
    {
        var page = await server.OpenAsync(Preview);
        await page.SetViewportSizeAsync(1280, 800);
        await page.EvaluateAsync("() => window.__sameDocument = true");
        await Assertions.Expect(Link(page, "Dashboard")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Group(page, "Reports")).Not.ToHaveAttributeAsync("open", "");

        await Link(page, "Projects").ClickAsync();
        await page.WaitForURLAsync($"**{Preview}/projects");
        await Assertions.Expect(Link(page, "Projects")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Link(page, "Dashboard")).Not.ToHaveAttributeAsync("aria-current", "page");

        await Group(page, "Reports").Locator("summary").ClickAsync();
        await Link(page, "Traffic").ClickAsync();
        await page.WaitForURLAsync($"**{Preview}/reports/traffic");
        await Assertions.Expect(Link(page, "Traffic")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Link(page, "Projects")).Not.ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Group(page, "Reports")).ToHaveAttributeAsync("data-active", "");

        await Link(page, "Dashboard").ClickAsync();
        await page.WaitForURLAsync(url => url.EndsWith(Preview, StringComparison.Ordinal));
        await Assertions.Expect(Link(page, "Dashboard")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Link(page, "Traffic")).Not.ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(Group(page, "Reports")).Not.ToHaveAttributeAsync("data-active", "");
        await Assertions.Expect(Group(page, "Reports")).Not.ToHaveAttributeAsync("open", "");
        Assert.True(await page.EvaluateAsync<bool>("() => window.__sameDocument === true"));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_link_below_another_marks_its_ancestor_link_current()
    {
        var page = await server.OpenAsync(Preview);
        await page.SetViewportSizeAsync(1280, 800);

        await page.Locator("header a", new() { HasText = "New project" }).ClickAsync();

        await page.WaitForURLAsync($"**{Preview}/projects/new");
        await Assertions.Expect(Link(page, "Projects")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(page.Locator("[data-k-breadcrumbs] [aria-current='page']")).ToHaveTextAsync("New");
    }
}
