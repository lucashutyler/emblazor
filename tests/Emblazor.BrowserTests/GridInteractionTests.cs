using System.Text.RegularExpressions;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class GridInteractionTests(SampleServer server)
{
    private const string People = "[data-e-id='egrid-people']";
    private const string Lab = "[data-e-id='egrid-lab']";
    private const string Few = "[data-e-id='egrid-few']";

    private static ILocator Cell(IPage page, string grid, int key, string column) =>
        page.Locator($"{grid} tr[data-e-key='{key}'] td[data-e-col='{column}']");

    private static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    private static List<IRequest> TrackPosts(IPage page)
    {
        var posts = new List<IRequest>();
        page.Request += (_, request) =>
        {
            if (request.Method == "POST")
            {
                posts.Add(request);
            }
        };
        return posts;
    }

    [Theory]
    [InlineData("Due", "2024-03-01T00:00")]
    [InlineData("Created", "2024-03-01T14:30")]
    public async Task A_date_time_cell_opens_with_its_value_and_leaving_it_alone_posts_nothing(string column, string shown)
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var posts = TrackPosts(page);
        var cell = Cell(page, "[data-e-id='egrid-dates']", 1, column);
        var text = await cell.TextContentAsync();

        await cell.DblClickAsync();
        await Expect(cell.Locator("input[type=datetime-local]")).ToHaveValueAsync(shown);
        await page.Locator("body").ClickAsync(new() { Position = new() { X = 1, Y = 1 } });
        await Expect(cell.Locator("input")).ToHaveCountAsync(0);
        await page.SettleAsync();

        await Expect(cell).ToHaveTextAsync(text!);
        Assert.Empty(posts);
    }

    [Fact]
    public async Task A_single_click_on_a_cell_does_not_start_an_edit()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, People, 5, "Name");

        await cell.ClickAsync();
        await page.SettleAsync();

        await Expect(cell).ToBeFocusedAsync();
        await Expect(cell.Locator("input")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_row_swapped_in_keeps_the_hidden_and_reordered_columns_its_tab_stop_and_its_checkbox()
    {
        var page = await server.OpenAsync("/probe/grid");
        await page.Locator($"{People} [data-e-columns-button]").ClickAsync();
        await page.Locator($"{People} [data-e-column-toggle='Email']").UncheckAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Locator($"{People} th[data-e-col='Name'] a").PressAsync("Alt+Shift+ArrowRight");
        await page.Locator($"{People} th[data-e-col='Name'] a").PressAsync("Alt+Shift+ArrowRight");
        var row = page.Locator($"{People} tr[data-e-key='7']");
        await row.Locator("[data-e-select]").CheckAsync();
        var order = await ColumnsOf(row);
        var active = Cell(page, People, 7, "Active");

        await active.DblClickAsync();
        await active.Locator("input[type=checkbox]").ClickAsync();
        await Expect(active).ToHaveAttributeAsync("data-state", "saved");

        Assert.Equal(order, await ColumnsOf(row));
        Assert.Equal(["Department", "Salary", "Name", "HiredOn", "Active"], order);
        await Expect(Cell(page, People, 7, "Email")).ToBeHiddenAsync();
        await Expect(row.Locator("[data-e-select]")).ToBeCheckedAsync();
        await Expect(row).ToHaveAttributeAsync("data-selected", "");
        await Expect(active).ToHaveAttributeAsync("tabindex", "0");
        await Expect(page.Locator($"{People} tbody [tabindex='0']")).ToHaveCountAsync(1);
    }

    private static Task<string[]> ColumnsOf(ILocator row) =>
        row.Locator("td[data-e-col]:not([hidden])").EvaluateAllAsync<string[]>("cells => cells.map(c => c.dataset.eCol)");

    [Fact]
    public async Task A_validation_error_is_shown_even_while_another_cell_is_being_edited()
    {
        var page = await server.OpenAsync("/probe/grid");
        var release = await page.HoldPostsAsync("**/probe/grid");
        var rejected = Cell(page, People, 6, "Name");
        var other = Cell(page, People, 8, "Name");

        await rejected.DblClickAsync();
        await rejected.Locator("input").FillAsync("a bad name");
        await other.DblClickAsync();
        release.SetResult();

        await Expect(rejected.Locator("[role=alert]")).ToHaveTextAsync("Names can't contain 'bad'.");
        await Expect(other.Locator("input")).ToBeFocusedAsync();
        await other.Locator("input").PressAsync("Escape");
        await rejected.DblClickAsync();
        await Expect(rejected.Locator("input")).ToHaveValueAsync("a bad name");
        await rejected.Locator("input").PressAsync("Escape");
        await Expect(rejected.Locator("[role=alert]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Editing_carries_on_after_an_editor_is_taken_out_of_the_page()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, People, 6, "Name");
        await cell.DblClickAsync();

        // Without the blur that a browser may or may not fire on removal, as some don't.
        await cell.EvaluateAsync("""
            cell => {
                cell.addEventListener('focusout', e => e.stopPropagation(), { once: true });
                cell.replaceChildren('replaced');
                delete cell.dataset.state;
            }
            """);
        var next = Cell(page, People, 8, "Name");
        await next.DblClickAsync();

        await Expect(next.Locator("input")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_double_click_on_a_row_action_posts_once()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var posts = TrackPosts(page);
        var release = await page.HoldPostsAsync("**/probe/grid-lab");

        await page.Locator($"{Few} tr[data-e-key='1'] [data-e-row-action='delete']").DblClickAsync();
        await page.SettleAsync();
        release.SetResult();

        await Expect(page.Locator($"{Few} tr[data-e-key='1']")).ToHaveCountAsync(0);
        Assert.Single(posts);
    }

    [Fact]
    public async Task Removing_rows_moves_focus_to_the_next_action_and_ends_with_the_empty_state()
    {
        var page = await server.OpenAsync("/probe/grid-lab");

        await page.Locator($"{Few} tr[data-e-key='1'] [data-e-row-action='delete']").PressAsync("Enter");
        await Expect(page.Locator($"{Few} tr[data-e-key='2'] [data-e-row-action='delete']")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Enter");

        await Expect(page.Locator($"{Few} tbody")).ToHaveTextAsync("Nobody left.");
        await Expect(page.Locator($"{Few} [data-e-table-wrapper]")).ToBeFocusedAsync();
        await Expect(page.Locator($"{Few} [data-e-summary]")).ToHaveTextAsync("0 rows");
    }

    [Fact]
    public async Task Removing_a_row_from_a_server_grid_updates_its_rows_summary_and_pager()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var summary = page.Locator($"{Lab} [data-e-summary]");
        await Expect(summary).ToHaveTextAsync("1–5 of 64 rows");

        await page.Locator($"{Lab} tr[data-e-key='2'] [data-e-row-action='delete']").ClickAsync();

        await Expect(summary).ToHaveTextAsync("1–5 of 63 rows");
        await Expect(page.Locator($"{Lab} tbody tr[data-e-key]")).ToHaveCountAsync(5);
        await Expect(page.Locator($"{Lab} tr[data-e-key='6']")).ToHaveCountAsync(1);
        await Expect(page.Locator($"{Lab} tr[data-e-key='3'] [data-e-row-action='delete']")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_saved_layout_is_versioned_can_be_reset_and_cannot_hide_every_column()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var reset = page.Locator($"{Lab} [data-e-reset-layout]");
        await Expect(reset).ToBeHiddenAsync();

        await page.Locator($"{Lab} [data-e-columns-button]").ClickAsync();
        await page.Locator($"{Lab} [data-e-column-toggle='Id']").UncheckAsync();
        await page.Locator($"{Lab} [data-e-column-toggle='Name']").UncheckAsync();
        await Expect(page.Locator($"{Lab} [data-e-column-toggle='Department']")).ToBeDisabledAsync();
        await page.Keyboard.PressAsync("Escape");
        Assert.Equal(1, await page.EvaluateAsync<int>("() => JSON.parse(localStorage.getItem('emblazor:grid:/probe/grid-lab:egrid-lab')).version"));

        await reset.ClickAsync();

        await Expect(page.Locator($"{Lab} th[data-e-col='Name']")).ToBeVisibleAsync();
        await Expect(page.Locator($"{Lab} th[data-e-col='Id']")).ToBeVisibleAsync();
        await Expect(reset).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData("""{"visible":{"Name":false}}""")]
    [InlineData("""{"version":1,"visible":{"Name":false},"order":["Salary","Name"],"widths":{"Name":400}}""")]
    public async Task A_saved_layout_is_ignored_when_it_is_unversioned_or_the_grid_no_longer_offers_the_feature(string layout)
    {
        var page = await server.OpenAsync("/probe/grid");
        // The paged grid on this page has no column picker, reordering or resizing.
        await page.EvaluateAsync("layout => localStorage.setItem('emblazor:grid:/probe/grid:egrid-paged', layout)", layout);

        await page.ReloadAsync();
        await page.WaitForFunctionAsync("() => globalThis.__emblazor !== undefined");
        await page.EvaluateAsync("() => globalThis.__emblazor.ready()");

        var paged = page.Locator("[data-e-id='egrid-paged']");
        await Expect(paged.Locator("th[data-e-col='Name']")).ToBeVisibleAsync();
        Assert.Equal("Name", await paged.Locator("th[data-e-col]").First.GetAttributeAsync("data-e-col"));
        Assert.Equal("", await paged.Locator("th[data-e-col='Name']").EvaluateAsync<string>("th => th.style.width"));
    }

    [Fact]
    public async Task Arrow_keys_reach_checkboxes_cells_and_row_actions_from_one_tab_stop()
    {
        var page = await server.OpenAsync("/probe/grid");
        var first = page.Locator($"{People} tbody tr[data-e-key]").First;
        var second = page.Locator($"{People} tbody tr[data-e-key]").Nth(1);
        await Expect(page.Locator($"{People} tbody [tabindex='0']")).ToHaveCountAsync(1);

        await first.Locator("[data-e-select]").FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Expect(first.Locator("td[data-e-col='Name']")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await Expect(first.Locator("[data-e-row-action='delete']")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await page.Keyboard.PressAsync("ArrowDown");
        await Expect(second.Locator("[data-e-row-action='promote']")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Home");
        await Expect(second.Locator("[data-e-select]")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Tab");
        Assert.False(await page.EvaluateAsync<bool>($"() => !!document.activeElement.closest(\"{People} tbody\")"));
    }

    [Fact]
    public async Task Space_does_not_start_an_edit_but_typing_and_F2_do()
    {
        var page = await server.OpenAsync("/probe/grid");
        var cell = Cell(page, People, 5, "Name");
        await cell.FocusAsync();

        await page.Keyboard.PressAsync("Space");
        await Expect(cell.Locator("input")).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("F2");
        await Expect(cell.Locator("input")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await page.Keyboard.PressAsync("x");
        await Expect(cell.Locator("input")).ToHaveValueAsync("x");
    }

    [Fact]
    public async Task Columns_resize_and_reorder_from_the_keyboard()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var name = page.Locator($"{Lab} th[data-e-col='Name']");
        var handle = name.Locator("[data-e-resize]");
        var before = (await name.BoundingBoxAsync())!.Width;

        await handle.PressAsync("Shift+ArrowRight");

        Assert.Equal(before + 50, (await name.BoundingBoxAsync())!.Width, 2.0);
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", new Regex("^\\d+$"));
        await name.PressAsync("Alt+Shift+ArrowLeft");
        Assert.Equal(["Name", "Id", "Department"], await HeaderOrder(page));
        await Expect(name).ToBeFocusedAsync();
    }

    private static Task<string[]> HeaderOrder(IPage page) =>
        page.Locator($"{Lab} th[data-e-col]").EvaluateAllAsync<string[]>("cells => cells.map(c => c.dataset.eCol)");

    [Fact]
    public async Task Columns_resize_and_reorder_by_dragging_and_stay_that_way_across_pages()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var name = page.Locator($"{Lab} th[data-e-col='Name']");
        var before = (await name.BoundingBoxAsync())!.Width;
        var handle = (await name.Locator("[data-e-resize]").BoundingBoxAsync())!;

        await page.Mouse.MoveAsync(handle.X + handle.Width / 2, handle.Y + handle.Height / 2);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(handle.X + 80, handle.Y + handle.Height / 2, new() { Steps = 5 });
        await page.Mouse.UpAsync();
        var resized = (await name.BoundingBoxAsync())!.Width;
        Assert.True(resized > before + 40, $"Resizing took the column from {before}px to {resized}px.");

        await page.Locator($"{Lab} th[data-e-col='Department']").DragToAsync(page.Locator($"{Lab} th[data-e-col='Id']"), new() { TargetPosition = new() { X = 3, Y = 5 } });
        Assert.Equal(["Department", "Id", "Name"], await HeaderOrder(page));

        var filter = page.Locator($"{Lab} [data-e-filter='Department']");
        await filter.PressSequentiallyAsync("Sales", new() { Delay = 30 });
        await Assertions.Expect(page).ToHaveURLAsync(new Regex("lab\\.q\\.Department=Sales"));
        await Expect(page.Locator(Lab)).Not.ToHaveAttributeAsync("aria-busy", "true");

        await Expect(filter).ToBeFocusedAsync();
        await Expect(filter).ToHaveAttributeAsync("name", "lab.q.Department");
        Assert.Equal(["Department", "Id", "Name"], await HeaderOrder(page));
        Assert.Equal(["Department", "Id", "Name"], await ColumnsOf(page.Locator($"{Lab} tbody tr[data-e-key]").First));
        Assert.Equal(resized, (await name.BoundingBoxAsync())!.Width, 2.0);
    }

    [Theory]
    [InlineData("Price", "1,50", "1")]
    [InlineData("Price", "1.234", "2")]
    [InlineData("Price", "1234,4", "2")]
    [InlineData("Price", "1.234 €", "2")]
    [InlineData("Price", "1234", "2")]
    [InlineData("Price", "123", "")]
    [InlineData("On", "01.03.2024", "1")]
    [InlineData("On", "1.3.2024", "1")]
    [InlineData("On", "2024-03-11", "3")]
    public async Task Loaded_and_paged_grids_match_the_same_rows_for_a_term_in_the_current_culture(string column, string term, string expected)
    {
        var page = await server.OpenAsync("/probe/grid-filters");

        foreach (var grid in new[] { "egrid-loaded", "egrid-paged" })
        {
            var filter = page.Locator($"[data-e-id='{grid}'] [data-e-filter='{column}']");
            await filter.FillAsync(term);
            await filter.PressAsync("Enter");

            var ids = page.Locator($"[data-e-id='{grid}'] tbody tr[data-e-key]:not([hidden])");
            await Expect(ids).ToHaveCountAsync(expected.Length);
            if (expected.Length > 0)
            {
                await Expect(ids).ToHaveAttributeAsync("data-e-key", expected);
            }
        }
    }

    [Fact]
    public async Task A_conditional_row_action_runs_from_the_browser_and_still_runs_after_its_row_is_refreshed()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var row = page.Locator("[data-e-id='egrid-guarded'] tr[data-e-key='3']");
        var salary = row.Locator("td[data-e-col='Salary']");
        var before = int.Parse((await salary.TextContentAsync())!);
        await Expect(page.Locator("[data-e-id='egrid-guarded'] tr[data-e-key='1'] [data-e-row-action='raise']")).ToBeDisabledAsync();

        await row.Locator("[data-e-row-action='raise']").ClickAsync();
        await Expect(salary).ToHaveTextAsync($"{before + 1}");
        await row.Locator("[data-e-row-action='raise']").ClickAsync();

        await Expect(salary).ToHaveTextAsync($"{before + 2}");
        Assert.Empty(server.ErrorsOn(page));
    }

    private static async Task<string[]> ExportAsync(IPage page, string grid)
    {
        var download = await page.RunAndWaitForDownloadAsync(() => page.Locator($"{grid} [data-e-export]").ClickAsync());
        using var reader = new StreamReader(await download.CreateReadStreamAsync());
        return (await reader.ReadToEndAsync()).Split("\r\n");
    }

    [Fact]
    public async Task A_paged_grid_exports_every_row_its_filters_leave_with_the_columns_as_shown()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        await page.Locator($"{Lab} th[data-e-col='Name']").PressAsync("Alt+Shift+ArrowLeft");
        var filter = page.Locator($"{Lab} [data-e-filter='Department']");
        await filter.FillAsync("Sales");
        await filter.PressAsync("Enter");
        var sales = server.Data.People.Query().Where(p => p.Department == Emblazor.Sample.Data.Department.Sales).ToList();
        await Expect(page.Locator($"{Lab} [data-e-summary]")).ToHaveTextAsync($"1–5 of {sales.Count} rows");

        var lines = await ExportAsync(page, Lab);

        Assert.True(sales.Count > 5);
        Assert.Equal("Name,Id,Department", lines[0].TrimStart('\uFEFF'));
        Assert.Equal(sales.Select(p => $"{p.Name},{p.Id},Sales").Order(), lines.Skip(1).Order());
        await Expect(page.Locator($"{Lab} tbody tr[data-e-key]")).ToHaveCountAsync(5);
    }

    [Fact]
    public async Task A_selection_is_kept_across_pages_and_reports_every_selected_row()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var toasts = page.Locator("[data-e-toast]");

        await Cell(page, Lab, 1, "Id").Locator("xpath=..").Locator("[data-e-select]").CheckAsync();
        // Row 8 starts selected and sits on the second page, which nobody has opened.
        await Expect(toasts.Last).ToContainTextAsync("2 selected: 1,8");
        await page.Locator($"{Lab} nav a[rel='next']").ClickAsync();
        await Expect(page.Locator($"{Lab} tr[data-e-key='8'] [data-e-select]")).ToBeCheckedAsync();
        await page.Locator($"{Lab} tr[data-e-key='7'] [data-e-select]").CheckAsync();
        await Expect(toasts.Last).ToContainTextAsync("3 selected: 1,7,8");
        await page.Locator($"{Lab} nav a[rel='prev']").ClickAsync();

        await Expect(page.Locator($"{Lab} tr[data-e-key='1'] [data-e-select]")).ToBeCheckedAsync();
    }

    [Fact]
    public async Task Select_all_covers_every_page_of_the_filtered_rows()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        var total = server.Data.People.Query().Count();

        await page.Locator($"{Lab} [data-e-select-all]").CheckAsync();
        await Expect(page.Locator("[data-e-toast]").Last).ToContainTextAsync($"{total} selected:");
        await page.Locator($"{Lab} nav a[rel='next']").ClickAsync();

        await Expect(page.Locator($"{Lab} tbody [data-e-select]:checked")).ToHaveCountAsync(5);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_loaded_grid_without_a_key_sorts_filters_and_exports_its_rows()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        const string Grid = "[data-e-id='egrid-keyless']";
        var cells = page.Locator($"{Grid} tbody tr:not([hidden]) td[data-e-col]");

        await page.Locator($"{Grid} th a").ClickAsync();
        await Expect(cells).ToHaveTextAsync(["apple", "pear", "plum"]);
        await page.Locator($"{Grid} [data-e-filter]").FillAsync("p");
        await page.Locator($"{Grid} [data-e-filter]").FillAsync("pl");

        await Expect(cells).ToHaveTextAsync(["apple", "plum"]);
    }

    [Fact]
    public async Task Exporting_more_rows_than_the_limit_says_so_instead_of_writing_part_of_them()
    {
        var page = await server.OpenAsync("/probe/grid-lab");

        await page.Locator("[data-e-id='egrid-huge'] [data-e-export]").ClickAsync();

        await Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("more than 10,000 rows");
    }

    [Fact]
    public async Task Sorting_filtering_and_paging_a_server_grid_leave_the_rest_of_the_page_as_it_was()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        // Client state that a page merge would reset: something typed outside the grid, and another grid's column widths.
        await page.EvaluateAsync("""
            () => {
                const details = document.createElement('details');
                details.open = true;
                details.innerHTML = '<summary>Notes</summary><input id="scratch">';
                document.querySelector("[data-e-id='egrid-lab']").before(details);
            }
            """);
        await page.Locator("#scratch").FillAsync("half typed");
        var sorted = page.Locator($"{Lab} th[data-e-col='Id']");

        await sorted.Locator("a").ClickAsync();
        await Expect(sorted).ToHaveAttributeAsync("aria-sort", "ascending");
        await page.Locator($"{Lab} nav a[rel='next']").ClickAsync();
        await Expect(page.Locator($"{Lab} [data-e-summary]")).ToHaveTextAsync("6–10 of 64 rows");
        await page.Locator($"{Lab} [data-e-filter='Department']").FillAsync("Sales");
        await Assertions.Expect(page).ToHaveURLAsync(new Regex("lab\\.q\\.Department=Sales"));
        await Expect(page.Locator(Lab)).Not.ToHaveAttributeAsync("aria-busy", "true");

        await Expect(page.Locator("#scratch")).ToHaveValueAsync("half typed");
        await Expect(page.Locator("details")).ToHaveAttributeAsync("open", "");
    }

    [Fact]
    public async Task A_grid_with_an_items_provider_sorts_filters_and_pages_in_the_browser()
    {
        var page = await server.OpenAsync("/probe/grid-lab");
        const string Grid = "[data-e-id='egrid-provided']";
        var names = page.Locator($"{Grid} tbody td[data-e-col='Name']");
        var expected = server.Data.People.Query().Select(p => p.Name).Where(n => n.Contains('a', StringComparison.OrdinalIgnoreCase))
            .AsEnumerable().Order(StringComparer.CurrentCulture).ToList();

        await page.Locator($"{Grid} [data-e-filter='Name']").FillAsync("a");
        await Expect(page.Locator($"{Grid} [data-e-summary]")).ToHaveTextAsync($"1–4 of {expected.Count} rows");
        await page.Locator($"{Grid} th a").ClickAsync();
        await Expect(page.Locator($"{Grid} th[data-e-col='Name']")).ToHaveAttributeAsync("aria-sort", "ascending");
        await page.Locator($"{Grid} nav a[rel='next']").ClickAsync();

        await Expect(page.Locator($"{Grid} [data-e-summary]")).ToHaveTextAsync($"5–8 of {expected.Count} rows");
        Assert.Equal(4, await names.CountAsync());
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_loaded_grid_exports_its_visible_rows_and_columns_without_running_formulas()
    {
        var page = await server.OpenAsync("/probe/grid");
        var name = Cell(page, People, 5, "Name");
        await name.DblClickAsync();
        await name.Locator("input").FillAsync("=1+1, \"x\"");
        await name.Locator("input").PressAsync("Enter");
        await Expect(name).ToHaveAttributeAsync("data-state", "saved");
        await page.Locator($"{People} [data-e-filter='Name']").FillAsync("=1");

        var lines = await ExportAsync(page, People);

        Assert.Equal("Name,Email,Department,Salary,Hired,Active", lines[0].TrimStart('\uFEFF'));
        Assert.StartsWith("\"'=1+1, \"\"x\"\"\",", Assert.Single(lines.Skip(1)));
    }

    [Fact]
    public async Task Select_all_in_a_loaded_grid_selects_only_the_rows_its_filter_shows()
    {
        var page = await server.OpenAsync("/probe/grid");
        await page.Locator($"{People} [data-e-filter='Name']").FillAsync("ada");
        var shown = await page.Locator($"{People} tbody tr[data-e-key]:not([hidden])").CountAsync();

        await page.Locator($"{People} [data-e-select-all]").CheckAsync();

        await Expect(page.Locator("[data-e-toast]")).ToContainTextAsync($"{shown} selected:");
        await Expect(page.Locator($"{People} tbody [data-e-select]:checked")).ToHaveCountAsync(shown);
    }

    [Fact]
    public async Task A_row_action_that_refreshes_its_row_shows_the_new_values()
    {
        var page = await server.OpenAsync("/probe/grid");
        var salary = Cell(page, People, 5, "Salary");
        var expected = server.Data.People.Find(5)!.Salary + 5000;

        await page.Locator($"{People} tr[data-e-key='5'] [data-e-row-action='promote']").ClickAsync();

        await Expect(salary).ToHaveAttributeAsync("data-e-value", expected.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
