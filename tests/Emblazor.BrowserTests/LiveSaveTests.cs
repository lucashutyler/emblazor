using static Microsoft.Playwright.Assertions;

namespace Emblazor.BrowserTests;

/// <summary>The save protocol of ADR 0013, between real tabs and a real server.</summary>
[Collection(nameof(SampleServer))]
public sealed class LiveSaveTests(SampleServer server)
{
    private static readonly LocatorAssertionsToHaveTextOptions Synced = new() { Timeout = 15000 };

    [Fact]
    public async Task A_burst_of_edits_arrives_as_a_few_ordered_saves()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var saves = await tab.CountAsync("save");

        for (var i = 1; i <= 15; i++)
        {
            await tab.TypeAsync($"D{i}", $"{i * 10}");
        }

        await tab.SavedAsync();
        Assert.InRange(saves(), 1, 4);
        Assert.Equal(Enumerable.Range(1, 15).Select(i => (object)(i * 10d)), Enumerable.Range(1, 15).Select(i => tab.StoredCell($"D{i}")!.Value!));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_save_whose_response_is_lost_is_retried_without_applying_twice()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var lost = 0;
        await tab.Page.RouteAsync("**/probe/spreadsheet*", async route =>
        {
            if (SpreadsheetPage.IsAction(route.Request, "save") && lost++ == 0)
            {
                await route.FetchAsync();
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });

        await tab.SelectAsync("A2");
        await tab.Page.ClickAsync("[data-e-menu-button=table]");
        await tab.Page.GetByRole(AriaRole.Menuitem, new() { Name = "Insert row above" }).ClickAsync();
        await Expect(tab.Cell("A3")).ToHaveTextAsync("Item 2");
        await tab.SavedAsync();

        Assert.Equal(2, lost);
        Assert.Equal(21, tab.Stored().Sheets[0].RowCount);
        Assert.Equal(1, tab.Stored().Revision);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Another_tab_gets_an_edit_and_recalculates()
    {
        var first = await SpreadsheetPage.OpenAsync(server);
        var second = await first.OpenAnotherAsync("Grace");

        await first.TypeAsync("B1", "50");

        await Expect(second.Cell("B1")).ToHaveTextAsync("50", Synced);
        await Expect(second.Cell("C1")).ToHaveTextAsync("100");
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task Only_one_of_two_tabs_gets_a_cell_they_both_open()
    {
        var first = await SpreadsheetPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");

        await first.Cell("B2").DblClickAsync();
        await first.Page.Keyboard.TypeAsync("9");
        await Expect(second.Cell("B2")).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await second.Cell("B2").DblClickAsync();

        await Expect(second.Notice).ToContainTextAsync("Ada is editing this.");
        await Expect(second.Editor).ToHaveCountAsync(0);
        await Expect(first.Editor).ToHaveCountAsync(1);

        await first.Page.Keyboard.PressAsync("Enter");
        await Expect(second.Cell("B2")).Not.ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await Expect(second.Cell("B2")).ToHaveTextAsync("29", Synced);
    }

    [Fact]
    public async Task A_grouped_change_is_dropped_whole_when_somebody_is_editing_part_of_it()
    {
        var first = await SpreadsheetPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.Cell("A5").DblClickAsync();
        await Expect(second.Cell("A5")).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });

        await second.SelectAsync("A4", "A5");
        await second.Page.Keyboard.PressAsync("ControlOrMeta+x");
        await second.SelectAsync("E4");
        await second.Page.Keyboard.PressAsync("ControlOrMeta+v");

        await Expect(second.Notice).ToContainTextAsync("someone else is editing it", new() { Timeout = 10000 });
        await Expect(second.Cell("A4")).ToHaveTextAsync("Item 4", Synced);
        await Expect(second.Cell("A5")).ToHaveTextAsync("Item 5");
        await Expect(second.Cell("E4")).ToHaveTextAsync("");
        Assert.Equal("Item 4", second.StoredCell("A4")!.Value);
        Assert.Null(second.StoredCell("E4"));
    }

    [Fact]
    public async Task An_abandoned_check_out_runs_out()
    {
        var first = await SpreadsheetPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.Cell("B3").DblClickAsync();
        await Expect(second.Cell("B3")).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });

        await first.Page.RouteAsync("**/*", route => route.AbortAsync());
        server.Time.Skip(TimeSpan.FromSeconds(46));

        await Expect(second.Cell("B3")).Not.ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await second.TypeAsync("B3", "33");
        await second.SavedAsync();
        Assert.Equal(33d, second.StoredCell("B3")!.Value);
    }

    [Fact]
    public async Task An_edit_made_before_a_long_disconnect_loses_to_a_newer_one()
    {
        var first = await SpreadsheetPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.Page.Clock.InstallAsync();
        await first.Page.GotoReadyAsync(first.Page.Url);
        await Expect(first.Cell("A1")).ToHaveTextAsync("Item 1");
        await first.Page.RouteAsync("**/probe/spreadsheet*", route => route.AbortAsync());
        await first.TypeAsync("B4", "old");
        await first.TypeAsync("B5", "kept");
        await second.TypeAsync("B4", "new");
        await second.SavedAsync();

        await first.Page.Clock.FastForwardAsync(60000);
        await Expect(first.Root).ToHaveAttributeAsync("data-state", "disconnected");
        await first.Page.UnrouteAllAsync();
        await first.Page.Clock.FastForwardAsync(60000);

        await Expect(first.Notice).ToContainTextAsync("someone else changed it while you were away", new() { Timeout = 10000 });
        await Expect(first.Notice).ToContainTextAsync("First B4 · old");
        await Expect(first.Cell("B4")).ToHaveTextAsync("new");
        Assert.Equal("new", first.StoredCell("B4")!.Value);
        Assert.Equal("kept", first.StoredCell("B5")!.Value);
    }

    [Fact]
    public async Task Editing_stops_soon_after_the_server_is_gone_and_resumes_with_nothing_lost()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.RouteAsync("**/probe/spreadsheet*", route => route.AbortAsync());
        await tab.TypeAsync("D2", "kept");

        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "disconnected", new() { Timeout = 10000 });
        await Expect(tab.Status).ToContainTextAsync("Editing is paused");
        await tab.SelectAsync("D3");
        await tab.Page.Keyboard.TypeAsync("x");
        await Expect(tab.Editor).ToHaveCountAsync(0);

        await tab.Page.UnrouteAllAsync();
        await tab.SavedAsync();
        Assert.Equal("kept", tab.StoredCell("D2")!.Value);
        await tab.TypeAsync("D3", "again");
        await Expect(tab.Cell("D3")).ToHaveTextAsync("again");
    }

    [Fact]
    public async Task Editing_stops_when_a_save_gets_no_answer()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.Clock.InstallAsync();
        await tab.Page.GotoReadyAsync(tab.Page.Url);
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Item 1");
        await tab.Page.RouteAsync("**/probe/spreadsheet*", _ => Task.CompletedTask);
        await tab.TypeAsync("D2", "slow");

        await tab.Page.Clock.RunForAsync(16000);

        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "disconnected");
        await Expect(tab.FormulaBar).ToHaveJSPropertyAsync("readOnly", true);
    }

    [Fact]
    public async Task A_refused_save_stops_editing_and_offers_both_ways_out()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);

        await tab.TypeAsync("D2", "reject me");

        await Expect(tab.Notice).ToContainTextAsync("That word isn't allowed.", new() { Timeout = 10000 });
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "disconnected");
        var download = await tab.Page.RunAndWaitForDownloadAsync(() => tab.Page.GetByRole(AriaRole.Button, new() { Name = "Download a copy" }).ClickAsync());
        var copy = Workbook.Load(await File.ReadAllBytesAsync(await download.PathAsync(), TestContext.Current.CancellationToken));
        Assert.Equal("reject me", copy.RowsOf(copy.Sheets[0].Id)[1].Cells[copy.Sheets[0].Columns[3].Id].Value);
    }

    [Fact]
    public async Task Undoing_more_than_one_save_can_hold_is_saved_in_parts()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var text = new string('x', 100);
        await PasteLinesAsync(tab, "E1", text, 12000);
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 30000 });

        await tab.Page.Keyboard.PressAsync("Delete");
        await Expect(tab.Cell("E1")).ToHaveTextAsync("");
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 30000 });
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Cell("E1")).ToHaveTextAsync($"{text}0");
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 30000 });

        Assert.Equal($"{text}11999", tab.StoredCell("E12000")!.Value);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Undoing_a_column_leaves_it_when_someone_else_has_written_in_it()
    {
        var first = await SpreadsheetPage.OpenAsync(server);
        var second = await first.OpenAnotherAsync("Grace");
        await first.SelectAsync("B1");
        await first.Page.ClickAsync("[data-e-menu-button=table]");
        await first.Page.GetByRole(AriaRole.Menuitem, new() { Name = "Insert column left" }).ClickAsync();
        await Expect(second.Cell("C1")).ToHaveTextAsync("1", Synced);

        await second.TypeAsync("B1", "Grace's");
        await Expect(first.Cell("B1")).ToHaveTextAsync("Grace's", Synced);
        await first.SelectAsync("A1");
        await first.Page.Keyboard.PressAsync("ControlOrMeta+z");

        await first.SavedAsync();
        await Expect(first.Cell("B1")).ToHaveTextAsync("Grace's");
        Assert.Equal("Grace's", first.StoredCell("B1")!.Value);
    }

    [Fact]
    public async Task An_edit_made_just_before_going_back_is_saved_to_the_page_it_was_made_on()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var address = new Uri(tab.Page.Url).PathAndQuery;
        await tab.Page.GotoReadyAsync("/probe");
        await tab.Page.EvaluateAsync("address => Blazor.navigateTo(address)", address);
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Item 1");

        await tab.TypeAsync("A1", "Last words");
        await tab.Page.EvaluateAsync("history.back()");
        await Expect(tab.Root).ToHaveCountAsync(0);

        for (var i = 0; i < 150 && !Equals(tab.StoredCell("A1")!.Value, "Last words"); i++)
        {
            await tab.Page.WaitForTimeoutAsync(100);
        }

        Assert.Equal("Last words", tab.StoredCell("A1")!.Value);
    }

    [Fact]
    public async Task A_move_too_large_for_one_save_empties_its_source_only_once_the_copy_is_saved()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var text = new string('x', 100);
        await PasteLinesAsync(tab, "E1", text, 4000);
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 30000 });

        await tab.Page.Keyboard.PressAsync("ControlOrMeta+x");
        await tab.SelectAsync("G1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");

        await Expect(tab.Cell("G1")).ToHaveTextAsync($"{text}0", new() { Timeout = 15000 });
        await Expect(tab.Cell("E1")).ToHaveTextAsync("", new() { Timeout = 30000 });
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 30000 });
        Assert.Equal($"{text}3999", tab.StoredCell("G4000")!.Value);
        Assert.Null(tab.StoredCell("E4000")?.Value);
        await tab.NoErrorsAsync();
    }

    private static async Task PasteLinesAsync(SpreadsheetPage tab, string address, string text, int count)
    {
        await tab.SelectAsync(address);
        await tab.Page.EvaluateAsync("""
            ([text, count]) => {
                const data = new DataTransfer();
                data.setData('text/plain', Array.from({ length: count }, (_, i) => `${text}${i}`).join('\n'));
                document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
            }
            """, new object[] { text, count });
        await Expect(tab.Cell(address)).ToHaveTextAsync($"{text}0", new() { Timeout = 15000 });
    }
}
