namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class ChartTests(SampleServer server)
{
    private static ILocator Chart(IPage page, string title) =>
        page.Locator("[data-e='chart']").Filter(new() { Has = page.Locator($"svg title:text-is('{title}')") });

    /// <summary>A chart has a drawing for wide containers and one for narrow ones, and shows one of them.</summary>
    private static ILocator Drawing(ILocator chart) => chart.Locator("svg[data-e-plot]:visible");

    [Fact]
    public async Task Focusing_a_bar_shows_its_value_and_arrows_move_between_bars()
    {
        var page = await server.OpenAsync("/components/chart");
        var chart = Chart(page, "Headcount by department");
        var tooltip = chart.Locator("[data-e-chart-tooltip]");
        await Assertions.Expect(tooltip).ToBeHiddenAsync();

        var first = Drawing(chart).Locator("[data-e-mark][tabindex='0']");
        await Assertions.Expect(first).ToHaveCountAsync(1);
        await first.FocusAsync();

        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip.Locator("[data-e-slot='label']")).ToHaveTextAsync("Engineering");
        await Assertions.Expect(tooltip.Locator("[data-e-slot='value']")).ToHaveTextAsync((await first.GetAttributeAsync("data-e-value"))!);
        await Assertions.Expect(tooltip.Locator("[data-e-slot='series']")).ToHaveTextAsync("Active");

        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(tooltip.Locator("[data-e-slot='label']")).ToHaveTextAsync("Design");
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(tooltip.Locator("[data-e-slot='series']")).ToHaveTextAsync("Inactive");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tooltip).ToBeHiddenAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Hovering_a_line_chart_shows_every_series_at_that_category()
    {
        var page = await server.OpenAsync("/components/chart");
        var chart = Chart(page, "Hires per year");

        await Drawing(chart).Locator("circle[data-e-mark][data-e-i='2'][data-e-s='0']").HoverAsync(new() { Force = true });

        var tooltip = chart.Locator("[data-e-chart-tooltip]");
        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip.Locator("[data-e-slot='rows'] > *")).ToHaveCountAsync(2);
        await Assertions.Expect(Drawing(chart).Locator("[data-e-crosshair]")).Not.ToHaveAttributeAsync("hidden", "");
        await Assertions.Expect(Drawing(chart).Locator("circle[data-e-i='2'][data-active]")).ToHaveCountAsync(2);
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
        var tooltip = chart.Locator("[data-e-chart-tooltip]");

        await Drawing(chart).Locator("[data-e-mark][data-e-i='1']").First.HoverAsync(new() { Force = true });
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
        var inactive = chart.Locator("[data-e-legend-item='2']");

        await Assertions.Expect(inactive).ToHaveAttributeAsync("aria-pressed", "true");
        await inactive.ClickAsync();

        await Assertions.Expect(inactive).ToHaveAttributeAsync("aria-pressed", "false");
        await Assertions.Expect(Drawing(chart).Locator("g[data-e-series='2']")).ToBeHiddenAsync();
        await inactive.PressAsync("Enter");
        await Assertions.Expect(Drawing(chart).Locator("g[data-e-series='2'] [data-e-mark]").First).ToBeVisibleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_narrow_chart_has_readable_labels_and_keeps_its_tooltips_and_legend()
    {
        var page = await server.OpenAsync("/components/chart");
        await page.SetViewportSizeAsync(380, 800);
        var chart = Chart(page, "Headcount by department");

        await Assertions.Expect(Drawing(chart)).ToHaveAttributeAsync("data-e-plot", "compact");
        Assert.InRange(await Drawing(chart).Locator("text").First.EvaluateAsync<double>(
            "text => parseFloat(getComputedStyle(text).fontSize) * text.getScreenCTM().a"), 9.5, 17);
        await Drawing(chart).Locator("[data-e-mark][data-e-i='1']").First.HoverAsync(new() { Force = true });
        await Assertions.Expect(chart.Locator("[data-e-chart-tooltip] [data-e-slot='label']")).ToHaveTextAsync("Design");

        await chart.Locator("[data-e-legend-item='2']").ClickAsync();
        await Assertions.Expect(Drawing(chart).Locator("g[data-e-series='2']")).ToBeHiddenAsync();
        await page.SetViewportSizeAsync(1200, 800);
        await Assertions.Expect(Drawing(chart)).ToHaveAttributeAsync("data-e-plot", "wide");
        await Assertions.Expect(Drawing(chart).Locator("g[data-e-series='2']")).ToBeHiddenAsync();
        Assert.Empty(server.ErrorsOn(page));
    }

    [Theory]
    [InlineData(380)]
    [InlineData(560)]
    [InlineData(700)]
    [InlineData(1280)]
    [InlineData(1800)]
    public async Task Chart_labels_never_overlap(int width)
    {
        var page = await server.OpenAsync("/components/chart");
        await page.SetViewportSizeAsync(width, 900);

        Assert.Empty(await page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('svg[data-e-plot]')].filter(svg => svg.checkVisibility()).flatMap(svg => {
                const labels = [...svg.querySelectorAll('text:not([transform])')].map(text => [text.textContent, text.getBoundingClientRect()]);
                return labels.flatMap(([a, x], i) => labels.slice(i + 1)
                    .filter(([, y]) => x.left < y.right - 1 && y.left < x.right - 1 && x.top < y.bottom - 3 && y.top < x.bottom - 3)
                    .map(([b]) => `${svg.querySelector('title').textContent}: ${a} / ${b}`));
            })
            """));
    }
}
