using Deque.AxeCore.Playwright;
using Emblazor.Sample.Gallery;

namespace Emblazor.BrowserTests;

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
        var button = page.Locator("button[form='ebutton-greet-form']");

        Assert.False(await button.Locator("[data-e-spinner]").IsVisibleAsync());

        var answer = await page.HoldPostsAsync("**/components/button");
        await button.ClickAsync();
        await Assertions.Expect(button.Locator("[data-e-spinner]")).ToBeVisibleAsync();
        answer.SetResult();
        await Assertions.Expect(button.Locator("[data-e-spinner]")).ToBeHiddenAsync();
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

        Assert.Equal("dark", await page.Locator("html").GetAttributeAsync("data-e-mode"));
    }

    [Fact]
    public async Task A_dialog_demo_opens_from_its_button_and_closes_with_escape()
    {
        var page = await server.OpenAsync("/components/dialog");
        var dialog = page.Locator("dialog#edialog-terms");

        await page.GetByRole(AriaRole.Button, new() { Name = "Read the terms" }).ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_demos_source_is_in_tabs_that_copy_what_they_show()
    {
        var page = await server.OpenAsync("/components/button");
        // Only Chromium takes these; the others let the copy through from the click, and pasting reads it back.
        if (TestBrowser.IsChromium)
        {
            await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        }

        var source = page.Locator(".demo-section__code").First;
        await source.Locator("summary").ClickAsync();

        await source.GetByRole(AriaRole.Tab, new() { Name = "ButtonDemo.razor.cs" }).ClickAsync();
        var shown = source.Locator("[data-e-tab-panel]:not([hidden]) code");
        await Assertions.Expect(shown).ToContainTextAsync("partial class ButtonDemo");
        await source.Locator("[data-e-tab-panel]:not([hidden]) [data-copy-code]").ClickAsync();

        await Assertions.Expect(source.Locator("[data-e-tab-panel]:not([hidden]) [data-copy-code]")).ToHaveTextAsync("Copied");
        var expected = await shown.TextContentAsync();
        await page.EvaluateAsync("() => document.body.appendChild(document.createElement('textarea')).setAttribute('aria-label', 'Pasted')");
        var pasted = page.GetByRole(AriaRole.Textbox, new() { Name = "Pasted" });
        await pasted.PressAsync("ControlOrMeta+v");
        Assert.Equal(expected, await pasted.InputValueAsync());
        await pasted.EvaluateAsync("box => box.remove()");
        var scan = await page.RunAxe();
        Assert.Empty(scan.Violations);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [InlineData(ColorScheme.Light)]
    [InlineData(ColorScheme.Dark)]
    public async Task Tokens_set_on_root_by_a_stylesheet_that_loads_first_win(ColorScheme scheme)
    {
        var page = await server.OpenAsync("/components/button");
        await page.EmulateMediaAsync(new() { ColorScheme = scheme });

        await page.EvaluateAsync("""
            () => document.head.insertAdjacentHTML("afterbegin", "<style>:root { --e-primary: #123456; --e-chart-1: #654321; }</style>")
            """);

        Assert.Equal(["#123456", "#654321"], await page.EvaluateAsync<string[]>("""
            () => ["--e-primary", "--e-chart-1"].map(name => getComputedStyle(document.documentElement).getPropertyValue(name).trim())
            """));
    }
}
