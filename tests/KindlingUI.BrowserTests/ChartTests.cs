namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ChartTests(SampleServer server)
{
    private static ILocator Chart(IPage page, string title) =>
        page.Locator("[data-k='chart']").Filter(new() { Has = page.Locator($"svg title:text-is('{title}')") });

    [Fact]
    public async Task Focusing_a_bar_shows_its_value_and_arrows_move_between_bars()
    {
        var page = await server.OpenAsync("/components/chart");
        var chart = Chart(page, "Headcount by department");
        var tooltip = chart.Locator("[data-k-chart-tooltip]");
        await Assertions.Expect(tooltip).ToBeHiddenAsync();

        var first = chart.Locator("[data-k-mark][tabindex='0']");
        await Assertions.Expect(first).ToHaveCountAsync(1);
        await first.FocusAsync();

        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip.Locator("[data-k-slot='label']")).ToHaveTextAsync("Engineering");
        await Assertions.Expect(tooltip.Locator("[data-k-slot='value']")).ToHaveTextAsync((await first.GetAttributeAsync("data-k-value"))!);
        await Assertions.Expect(tooltip.Locator("[data-k-slot='series']")).ToHaveTextAsync("Active");

        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tooltip.Locator("[data-k-slot='label']")).ToHaveTextAsync("Design");
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(tooltip.Locator("[data-k-slot='series']")).ToHaveTextAsync("Inactive");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tooltip).ToBeHiddenAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Hovering_a_line_chart_shows_every_series_at_that_category()
    {
        var page = await server.OpenAsync("/components/chart");
        var chart = Chart(page, "Hires per year");

        await chart.Locator("circle[data-k-mark][data-k-i='2'][data-k-s='0']").HoverAsync(new() { Force = true });

        var tooltip = chart.Locator("[data-k-chart-tooltip]");
        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip.Locator("[data-k-slot='rows'] > *")).ToHaveCountAsync(2);
        await Assertions.Expect(chart.Locator("[data-k-crosshair]")).Not.ToHaveAttributeAsync("hidden", "");
        await Assertions.Expect(chart.Locator("circle[data-k-i='2'][data-active]")).ToHaveCountAsync(2);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [InlineData("default", "Headcount by department")]
    [InlineData("bootstrap", "Headcount by department")]
    [InlineData("tailwind", "Headcount by department")]
    [InlineData("shadcn", "Headcount by department")]
    [InlineData("default", "Hires per year")]
    [InlineData("default", "Total headcount")]
    [InlineData("default", "Share of headcount")]
    public async Task Hovering_a_mark_paints_its_tooltip(string theme, string title)
    {
        var page = await server.OpenAsync($"/gallery/preferences?theme={theme}&returnUrl=%2Fcomponents%2Fchart");
        var chart = Chart(page, title).First;
        var tooltip = chart.Locator("[data-k-chart-tooltip]");

        await chart.Locator("[data-k-mark][data-k-i='1']").First.HoverAsync(new() { Force = true });
        await Assertions.Expect(tooltip).ToBeVisibleAsync();

        // ToBeVisibleAsync passes for an element that clip-path keeps from painting, so compare the pixels.
        var box = (await tooltip.BoundingBoxAsync())!;
        var clip = new PageScreenshotOptions { Animations = ScreenshotAnimations.Disabled, Clip = new() { X = box.X, Y = box.Y, Width = box.Width, Height = box.Height } };
        var shown = await page.ScreenshotAsync(clip);
        await tooltip.EvaluateAsync("element => { element.style.visibility = 'hidden'; }");
        Assert.NotEqual(shown, await page.ScreenshotAsync(clip));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Legend_entries_toggle_their_series()
    {
        var page = await server.OpenAsync("/components/chart");
        var chart = Chart(page, "Headcount by department");
        var inactive = chart.Locator("[data-k-legend-item='2']");

        await Assertions.Expect(inactive).ToHaveAttributeAsync("aria-pressed", "true");
        await inactive.ClickAsync();

        await Assertions.Expect(inactive).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(chart.Locator("g[data-k-series='2']")).ToBeHiddenAsync();
        await inactive.PressAsync("Enter");
        await Assertions.Expect(chart.Locator("g[data-k-series='2'] [data-k-mark]").First).ToBeVisibleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }
}
