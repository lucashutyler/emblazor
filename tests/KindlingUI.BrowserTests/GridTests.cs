namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class GridTests(SampleServer server)
{
    private const string Grid = "[data-k-id='kgrid-people']";

    private static ILocator Cell(IPage page, int key, string column) =>
        page.Locator($"{Grid} tr[data-k-key='{key}'] td[data-k-col='{column}']");

    [Fact]
    public async Task Sorting_loaded_rows_reorders_them_in_the_browser_and_records_it_in_the_url()
    {
        var page = await server.OpenAsync("/probe/grid");
        var requests = 0;
        page.Request += (_, _) => requests++;

        await page.Locator($"{Grid} th[data-k-col='Salary'] a").ClickAsync();
        await page.Locator($"{Grid} th[data-k-col='Salary'] a").ClickAsync();

        var salaries = await page.Locator($"{Grid} tbody tr[data-k-key] td[data-k-col='Salary']").EvaluateAllAsync<decimal[]>("cells => cells.map(c => Number(c.dataset.kSort))");
        Assert.Equal(salaries.OrderByDescending(s => s), salaries);
        Assert.Equal("descending", await page.Locator($"{Grid} th[data-k-col='Salary']").GetAttributeAsync("aria-sort"));
        Assert.Contains("people.sort=-Salary", page.Url);
        Assert.Equal(0, requests);
    }

    [Fact]
    public async Task A_grid_wider_than_a_phone_scrolls_inside_its_wrapper_without_widening_the_page()
    {
        var page = await server.OpenAsync("/probe/grid");

        await page.SetViewportSizeAsync(390, 800);

        var tableWidth = await page.Locator($"{Grid} table").EvaluateAsync<double>("table => table.getBoundingClientRect().width");
        var pageWidths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
        Assert.True(tableWidth > 390, $"The probe grid is {tableWidth}px wide, too narrow to test overflow.");
        Assert.Equal(pageWidths[1], pageWidths[0]);
    }

    [Fact]
    public async Task Filtering_hides_rows_that_do_not_match_and_updates_the_summary()
    {
        var page = await server.OpenAsync("/probe/grid");

        await page.Locator($"{Grid} input[data-k-filter='Name']").FillAsync("ada");

        var visibleNames = await page.Locator($"{Grid} tbody tr[data-k-key]:not([hidden]) td[data-k-col='Name']").AllTextContentsAsync();
        Assert.NotEmpty(visibleNames);
        Assert.All(visibleNames, name => Assert.Contains("ada", name, StringComparison.OrdinalIgnoreCase));
        Assert.Matches(@"^\d+ of \d+ rows$", await page.Locator($"{Grid} [data-k-summary]").TextContentAsync());
        Assert.Contains("people.q.Name=ada", page.Url);
    }

    [Fact]
    public async Task Editing_a_cell_saves_it_on_the_server_and_shows_the_formatted_value()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, 5, "Salary");

        await cell.ClickAsync();
        await cell.Locator("input").FillAsync("123456");
        await cell.Locator("input").PressAsync("Enter");

        await Assertions.Expect(cell).ToHaveTextAsync("$123,456");
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-k-value", "123456");
        var reloaded = await server.OpenAsync("/probe/grid");
        await Assertions.Expect(Cell(reloaded, 5, "Salary")).ToHaveTextAsync("$123,456");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_rejected_edit_keeps_the_editor_open_with_the_server_message()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, 6, "Name");
        var original = await cell.TextContentAsync();

        await cell.ClickAsync();
        await cell.Locator("input").FillAsync("a bad name");
        await cell.Locator("input").PressAsync("Enter");

        await Assertions.Expect(cell.Locator("[role=alert]")).ToHaveTextAsync("Names can't contain 'bad'.");
        await Assertions.Expect(cell.Locator("input")).ToHaveValueAsync("a bad name");
        await cell.Locator("input").PressAsync("Escape");
        await Assertions.Expect(cell).ToHaveTextAsync(original!);
    }

    [Fact]
    public async Task Editing_a_templated_cell_swaps_in_the_row_rendered_on_the_server()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, 7, "Active");
        var wasActive = await cell.GetAttributeAsync("data-k-value") == "true";

        await cell.ClickAsync();
        await cell.Locator("input[type=checkbox]").ClickAsync();

        await Assertions.Expect(cell).ToContainTextAsync(wasActive ? "Away" : "Active");
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-k-value", wasActive ? "false" : "true");
    }

    [Fact]
    public async Task Deleting_a_row_asks_first_then_removes_it()
    {
        var page = await server.OpenAsync("/probe/grid");
        var row = page.Locator($"{Grid} tr[data-k-key='9']");

        await row.Locator("[data-k-row-action='delete']").ClickAsync();
        await page.Locator("dialog[open] [data-k-slot='confirm']").ClickAsync();

        await Assertions.Expect(row).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-k-toast]")).ToContainTextAsync("Deleted.");
    }

    [Fact]
    public async Task Hiding_a_column_is_remembered_across_reloads()
    {
        var page = await server.OpenAsync("/probe/grid");

        await page.Locator($"{Grid} [data-k-columns-button]").ClickAsync();
        await page.Locator($"{Grid} [data-k-column-toggle='Email']").UncheckAsync();
        await Assertions.Expect(page.Locator($"{Grid} th[data-k-col='Email']")).ToBeHiddenAsync();

        await page.ReloadAsync();
        await page.WaitForFunctionAsync("() => document.querySelector(\"[data-k-column-toggle='Email']\")?.checked === false");
        await Assertions.Expect(page.Locator($"{Grid} th[data-k-col='Email']")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Paging_a_server_grid_swaps_in_the_next_page_without_loading_the_page()
    {
        var page = await server.OpenAsync("/probe/grid");
        var loads = TrackPageLoads(page);

        await page.Locator("[data-k-id='kgrid-paged'] nav a[rel='next']").ClickAsync();

        await Assertions.Expect(page.Locator("[data-k-id='kgrid-paged'] [data-k-summary]")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex(@"^11–20 of \d+ rows$"));
        Assert.EndsWith("/probe/grid?paged.page=2", page.Url);
        Assert.Empty(loads);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Sorting_a_server_grid_swaps_in_the_sorted_rows_without_loading_the_page()
    {
        var page = await server.OpenAsync("/probe/grid");
        var loads = TrackPageLoads(page);
        var salary = page.Locator("[data-k-id='kgrid-paged'] th[data-k-col='Salary']");

        await salary.Locator("a").ClickAsync();

        await Assertions.Expect(salary).ToHaveAttributeAsync("aria-sort", "ascending");
        var salaries = await page.Locator("[data-k-id='kgrid-paged'] tbody tr[data-k-key] td[data-k-col='Salary']").EvaluateAllAsync<decimal[]>("cells => cells.map(c => Number(c.dataset.kSort))");
        Assert.Equal(salaries.Order(), salaries);
        Assert.Contains("paged.sort=Salary", page.Url);
        Assert.Empty(loads);
    }

    [Fact]
    public async Task Filtering_a_server_grid_keeps_the_typed_text_focus_and_scroll_and_fetches_only_the_grid()
    {
        var page = await server.OpenAsync("/probe/grid");
        var loads = TrackPageLoads(page);
        var regions = new List<string>();
        page.Response += (_, response) =>
        {
            if (response.Request.Headers.ContainsKey("kindling-region"))
            {
                regions.Add(response.Request.Headers["kindling-region"]);
            }
        };
        var grid = page.Locator("[data-k-id='kgrid-paged']");
        var filter = grid.Locator("[data-k-filter='Name']");
        var term = (await grid.Locator("tbody tr[data-k-key] td[data-k-col='Name']").First.InnerTextAsync())[..3];
        await filter.ScrollIntoViewIfNeededAsync();
        var scroll = await page.EvaluateAsync<double>("() => scrollY");

        await filter.PressSequentiallyAsync(term, new() { Delay = 50 });

        await Assertions.Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex($@"paged\.q\.Name={term}$"));
        await Assertions.Expect(grid).Not.ToHaveAttributeAsync("aria-busy", "true");
        var names = await grid.Locator("tbody tr[data-k-key] td[data-k-col='Name']").AllInnerTextsAsync();
        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.Contains(term, name, StringComparison.OrdinalIgnoreCase));
        await Assertions.Expect(filter).ToHaveValueAsync(term);
        await Assertions.Expect(filter).ToBeFocusedAsync();
        Assert.Equal(scroll, await page.EvaluateAsync<double>("() => scrollY"));
        Assert.All(regions, region => Assert.Equal("kgrid-paged", region));
        Assert.Empty(loads);
        Assert.Empty(server.ErrorsOn(page));
    }

    private static List<string> TrackPageLoads(IPage page)
    {
        var loads = new List<string>();
        page.Request += (_, request) =>
        {
            // Blazor's enhanced navigation fetches whole pages with blazor-enhanced-nav in the Accept header.
            if (request.ResourceType == "document" || (request.Headers.TryGetValue("accept", out var accept) && accept.Contains("blazor-enhanced-nav")))
            {
                loads.Add(request.Url);
            }
        };
        return loads;
    }
}
