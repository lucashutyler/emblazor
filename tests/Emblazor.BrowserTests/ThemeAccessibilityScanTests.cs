using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Emblazor.Sample.Gallery;

namespace Emblazor.BrowserTests;

/// <summary>Every gallery page, in every theme, light and dark, checked by axe.</summary>
[Collection(nameof(SampleServer))]
public sealed class ThemeAccessibilityScanTests(SampleServer server)
{
    private const int PagesAtOnce = 4;

    // Experimental in axe, and it reads a toolbar glyph such as "B" as the button's label (WCAG 2.5.3 exempts symbols).
    private static readonly AxeRunOptions Options = new()
    {
        Rules = new() { ["label-content-name-mismatch"] = new RuleOptions { Enabled = false } },
    };

    private static bool IsKnown(string rule, string target) => rule switch
    {
        // The app shell demo frames the same app twice, at two sizes.
        "landmark-unique" => target.Contains("iframe"),
        // WCAG 1.4.3 exempts disabled controls, but axe can't tell that this text belongs to a disabled input.
        "color-contrast" => target.Contains("div[data-disabled=\"\"]") && target.Contains("[data-e-prompt=\"\"]"),
        _ => false,
    };

    public static TheoryData<string, string> ThemesAndModes()
    {
        var data = new TheoryData<string, string>();
        foreach (var theme in EmblazorThemes.All)
        {
            data.Add(theme.Name, "light");
            data.Add(theme.Name, "dark");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ThemesAndModes))]
    public async Task Gallery_pages_have_no_axe_violations(string theme, string mode)
    {
        await using var context = await server.NewContextAsync(new()
        {
            ColorScheme = mode == "dark" ? ColorScheme.Dark : ColorScheme.Light,
            // Entrance animations would have axe measure the contrast of half-faded text.
            ReducedMotion = ReducedMotion.Reduce,
        });
        var setup = await context.NewPageAsync();
        await setup.GotoReadyAsync($"/gallery/preferences?theme={theme}&mode={mode}&returnUrl=%2F");

        var routes = DemoCatalog.All.Select(e => e.Route).Prepend(DemoCatalog.KitchenSinkRoute).Prepend("/").ToList();
        var found = new System.Collections.Concurrent.ConcurrentBag<string>();
        await Parallel.ForEachAsync(routes, new ParallelOptions { MaxDegreeOfParallelism = PagesAtOnce }, async (route, _) =>
        {
            var page = await context.NewPageAsync();
            await page.GotoReadyAsync(route);
            try
            {
                await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            }
            catch (TimeoutException)
            {
                // On a loaded runner Firefox sometimes never reports a quiet network. The page is up and set up by
                // now, so it is scanned as it stands.
            }

            // axe waits for every frame to answer, and in WebKit a lazy one that was never scrolled to doesn't.
            await page.EvaluateAsync("""
                () => Promise.all([...document.querySelectorAll('iframe[loading=lazy]')].map(frame => new Promise(loaded => {
                    frame.addEventListener('load', loaded, { once: true });
                    frame.loading = 'eager';
                    frame.src = frame.src;
                })))
                """);
            var result = await page.RunAxe(Options);
            foreach (var violation in result.Violations)
            {
                foreach (var node in violation.Nodes)
                {
                    if (IsKnown(violation.Id, $"{node.Target}"))
                    {
                        continue;
                    }

                    found.Add($"{route} {violation.Id} {node.Target} :: {node.Any.Concat(node.All).Concat(node.None).FirstOrDefault()?.Message}");
                }
            }

            await page.CloseAsync();
        });

        Assert.True(found.IsEmpty, $"{found.Count} violations in {theme} {mode}:\n{string.Join('\n', found.Order(StringComparer.Ordinal))}");
    }
}
