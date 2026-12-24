namespace Emblazor.BrowserTests;

/// <summary>
/// Checks a deployed gallery through whatever stands in front of it: set <c>EMBLAZOR_LIVE_DEMO</c> to its address after
/// running tools/live-demo/deploy.sh.
/// </summary>
[Collection(nameof(SampleServer))]
public sealed class LiveDemoTests(SampleServer server)
{
    private static readonly string? Address = Environment.GetEnvironmentVariable("EMBLAZOR_LIVE_DEMO");

    private async Task<IPage> OpenAsVisitorAsync(string route)
    {
        Assert.SkipWhen(string.IsNullOrEmpty(Address), "Set EMBLAZOR_LIVE_DEMO to the address of a deployed gallery.");
        var context = await server.Browser!.NewContextAsync(new() { BaseURL = Address });
        var page = await context.NewPageAsync();
        await page.GotoReadyAsync(route);
        return page;
    }

    [Fact]
    public async Task Every_page_loads_without_script_errors_or_missing_files()
    {
        var page = await OpenAsVisitorAsync("/");
        var problems = new List<string>();
        page.PageError += (_, error) => problems.Add($"{page.Url}: {error}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                problems.Add($"{page.Url}: {message.Text}");
            }
        };

        foreach (var route in DemoRoutes.All().Select(row => row.Data))
        {
            await page.GotoReadyAsync(route);
        }

        Assert.Empty(problems);
    }

    [Fact]
    public async Task A_visitors_edits_last_through_a_long_visit_and_stay_theirs()
    {
        var page = await OpenAsVisitorAsync("/components/grid");
        var others = await OpenAsVisitorAsync("/components/grid");

        await RenameAsync(page, 0, "Only Mine");
        for (var i = 1; i <= 60; i++)
        {
            await RenameAsync(page, 1, $"Edit {i}");
        }

        await page.GotoReadyAsync("/components/grid");
        await others.GotoReadyAsync("/components/grid");
        await Assertions.Expect(Name(page, 0)).ToHaveTextAsync("Only Mine");
        await Assertions.Expect(Name(page, 1)).ToHaveTextAsync("Edit 60");
        await Assertions.Expect(Name(others, 0)).Not.ToHaveTextAsync("Only Mine");
    }

    private static ILocator Name(IPage page, int row) => page.Locator("[data-e-id=egrid-editing] tbody tr").Nth(row).Locator("td").First;

    private static async Task RenameAsync(IPage page, int row, string name)
    {
        var cell = Name(page, row);
        await cell.DblClickAsync();
        await cell.Locator("input").FillAsync(name);
        await page.RunAndWaitForResponseAsync(() => cell.Locator("input").PressAsync("Enter"), response => response.Request.Method == "POST" && response.Ok);
        await Assertions.Expect(cell).ToHaveTextAsync(name);
    }
}
