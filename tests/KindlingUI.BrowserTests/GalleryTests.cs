using KindlingUI.Sample.Gallery;

namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class GalleryTests(SampleServer server)
{
    public static TheoryData<string> Routes() => new(DemoCatalog.All.Select(e => e.Route).Prepend(DemoCatalog.KitchenSinkRoute).Prepend("/"));

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Gallery_pages_load_without_script_errors(string route)
    {
        var page = await server.OpenAsync(route);

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("bootstrap")]
    [InlineData("tailwind")]
    [InlineData("shadcn")]
    public async Task Button_spinners_stay_hidden_until_an_action_is_pending(string theme)
    {
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fcomponents%2Fbutton");
        var button = page.Locator("button[form='kbutton-greet-form']");

        Assert.False(await button.Locator("[data-k-spinner]").IsVisibleAsync());

        await button.ClickAsync();
        await Assertions.Expect(button.Locator("[data-k-spinner]")).ToBeVisibleAsync();
        await Assertions.Expect(button.Locator("[data-k-spinner]")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Picking_a_theme_restyles_the_site_and_keeps_the_page()
    {
        var page = await server.OpenAsync("/components/dialog");

        await page.GetByRole(AriaRole.Navigation, new() { Name = "Theme" }).GetByRole(AriaRole.Link, new() { Name = "Bootstrap" }).ClickAsync();
        await page.WaitForURLAsync("**/components/dialog");

        Assert.Equal("bootstrap", await page.Locator("html").GetAttributeAsync("data-gallery-theme"));
        Assert.Equal(1, await page.Locator("link[href*='bootstrap.min']").CountAsync());
        Assert.Equal("true", await page.GetByRole(AriaRole.Link, new() { Name = "Bootstrap" }).GetAttributeAsync("aria-current"));
    }

    [Fact]
    public async Task Picking_dark_mode_marks_the_document_dark()
    {
        var page = await server.OpenAsync("/");

        await page.GetByRole(AriaRole.Link, new() { Name = "Dark" }).ClickAsync();
        await page.WaitForFunctionAsync("() => document.documentElement.classList.contains('dark')");

        Assert.Equal("dark", await page.Locator("html").GetAttributeAsync("data-k-mode"));
    }

    [Fact]
    public async Task A_dialog_demo_opens_from_its_button_and_closes_with_escape()
    {
        var page = await server.OpenAsync("/components/dialog");
        var dialog = page.Locator("dialog#kdialog-terms");

        await page.GetByRole(AriaRole.Button, new() { Name = "Read the terms" }).ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToBeHiddenAsync();
    }
}
