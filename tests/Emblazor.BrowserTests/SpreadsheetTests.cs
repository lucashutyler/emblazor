using System.Text;
using static Microsoft.Playwright.Assertions;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class SpreadsheetTests(SampleServer server)
{
    private static async Task RunAsync(SpreadsheetPage tab, string menu, string item)
    {
        await tab.Page.ClickAsync($"[data-e-menu-button={menu}]");
        await tab.Page.GetByRole(AriaRole.Menuitem, new() { Name = item, Exact = true }).ClickAsync();
    }

    private static Task PasteAsync(SpreadsheetPage tab, string text, string html = "") => tab.Page.EvaluateAsync("""
        ([text, html]) => {
            const data = new DataTransfer();
            data.setData('text/plain', text);
            if (html) data.setData('text/html', html);
            document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
        }
        """, new[] { text, html });

    [Fact]
    public async Task Typing_replaces_f2_edits_and_escape_cancels()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);

        await tab.SelectAsync("A1");
        await tab.Page.Keyboard.TypeAsync("Chair");
        await tab.Page.Keyboard.PressAsync("Tab");
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Chair");
        await Expect(tab.Cell("B1")).ToBeFocusedAsync();

        await tab.Page.Keyboard.PressAsync("ArrowLeft");
        await tab.Page.Keyboard.PressAsync("F2");
        await tab.Page.Keyboard.TypeAsync("s");
        await tab.Page.Keyboard.PressAsync("Enter");
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Chairs");
        await Expect(tab.Cell("A2")).ToBeFocusedAsync();

        await tab.Page.Keyboard.TypeAsync("never mind");
        await tab.Page.Keyboard.PressAsync("Escape");
        await Expect(tab.Cell("A2")).ToHaveTextAsync("Item 2");
        await Expect(tab.Cell("A2")).ToBeFocusedAsync();
        await tab.NoErrorsAsync();
    }

    [Theory]
    [InlineData("default")]
    [InlineData("bootstrap")]
    public async Task The_parts_fit_together_and_menus_show(string theme)
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.GotoReadyAsync($"/gallery/preferences?theme={theme}&returnUrl={Uri.EscapeDataString(new Uri(tab.Page.Url).PathAndQuery)}");
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Item 1");

        var bar = (await tab.FormulaBar.Locator("..").BoundingBoxAsync())!;
        var grid = (await tab.Root.Locator("[data-e-slot=grid]").BoundingBoxAsync())!;
        Assert.Equal(bar.Y + bar.Height, grid.Y, 1d);

        await tab.Page.ClickAsync("[data-e-menu-button=table]");
        await Expect(tab.Page.GetByRole(AriaRole.Menuitem, new() { Name = "Insert row above" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Many_columns_do_not_widen_a_grid_the_spreadsheet_is_in()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);

        await tab.Root.EvaluateAsync("root => { const grid = document.createElement('div'); grid.style.cssText = 'display: grid; width: 600px'; root.replaceWith(grid); grid.append(root); }");

        Assert.Equal(600d, (await tab.Root.BoundingBoxAsync())!.Width, 1d);
    }

    [Fact]
    public async Task The_formula_bar_edits_the_selected_cell()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("C3");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=B3*2");

        await tab.FormulaBar.FillAsync("=SUM(B1:B4)");
        await tab.FormulaBar.PressAsync("Enter");

        await Expect(tab.Cell("C3")).ToHaveTextAsync("10");
        await tab.SavedAsync();
        Assert.Equal(10d, tab.StoredCell("C3")!.Value);
        Assert.NotNull(tab.StoredCell("C3")!.Formula);
    }

    [Fact]
    public async Task A_formula_can_name_another_sheet()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("E1", "=Second!A1");

        await Expect(tab.Cell("E1")).ToHaveTextAsync("Only row");
        await tab.SelectAsync("E1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=Second!A1");
    }

    [Fact]
    public async Task Undo_and_redo_follow_edits_formats_and_structure()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("B1", "7");
        await tab.SelectAsync("A1", "B1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+b");
        await Expect(tab.Cell("A1")).ToHaveAttributeAsync("data-bold", "");
        await tab.SelectAsync("A2");
        await RunAsync(tab, "table", "Delete rows");
        await Expect(tab.Cell("A2")).ToHaveTextAsync("Item 3");

        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Cell("A2")).ToHaveTextAsync("Item 2");
        await Expect(tab.Cell("C2")).ToHaveTextAsync("4");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Cell("A1")).Not.ToHaveAttributeAsync("data-bold", "");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Cell("B1")).ToHaveTextAsync("1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+Shift+z");
        await Expect(tab.Cell("B1")).ToHaveTextAsync("7");

        await tab.SavedAsync();
        Assert.Equal(7d, tab.StoredCell("B1")!.Value);
        Assert.Equal("Item 2", tab.StoredCell("A2")!.Value);
        Assert.Equal(20, tab.Stored().Sheets[0].RowCount);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Formulas_follow_rows_and_columns_that_come_and_go()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("D1", "=SUM(B1:B4)");

        await tab.SelectAsync("B2");
        await RunAsync(tab, "table", "Insert row below");
        await tab.TypeAsync("B3", "100");
        await Expect(tab.Cell("D1")).ToHaveTextAsync("110");
        await tab.SelectAsync("A1");
        await RunAsync(tab, "table", "Insert column left");
        await tab.SelectAsync("E1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=SUM(C1:C5)");

        // The end of the range goes, and the range with it only as far as the next row.
        await tab.SelectAsync("A5");
        await RunAsync(tab, "table", "Delete rows");
        await tab.SelectAsync("E1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=SUM(C1:C4)");
        await Expect(tab.Cell("E1")).ToHaveTextAsync("106");
        await tab.SavedAsync();
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Typing_below_the_last_row_makes_the_rows_in_between()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("A15");
        for (var i = 0; i < 10; i++)
        {
            await tab.Page.Keyboard.PressAsync("ArrowDown");
        }

        await tab.Page.Keyboard.TypeAsync("Far below");
        await tab.Page.Keyboard.PressAsync("Enter");

        await Expect(tab.Cell("A25")).ToHaveTextAsync("Far below");
        await tab.SavedAsync();
        Assert.Equal(25, tab.Stored().Sheets[0].RowCount);
        Assert.Equal("Far below", tab.StoredCell("A25")!.Value);
    }

    [Fact]
    public async Task Copied_formulas_move_their_references_and_cut_cells_take_theirs_along()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("C1", "C2");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.SelectAsync("E3");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        await Expect(tab.Cell("E4")).ToHaveTextAsync("0");
        await tab.SelectAsync("E3");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=D3*2");

        await tab.SelectAsync("B5");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+x");
        await tab.SelectAsync("F5");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        await Expect(tab.Cell("B5")).ToHaveTextAsync("");
        await tab.SelectAsync("C5");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=F5*2");
        await Expect(tab.Cell("C5")).ToHaveTextAsync("10");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Cells_from_elsewhere_are_pasted_with_their_values_and_formats()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("E1");
        await PasteAsync(tab, "1,200.50\t25%\r\n\"two\r\nlines\"\t2024-02-29\r\n");
        await Expect(tab.Cell("E1")).ToHaveTextAsync("1,200.50");
        await Expect(tab.Cell("F1")).ToHaveTextAsync("25%");
        await Expect(tab.Cell("F2")).ToHaveTextAsync("2/29/2024");

        await tab.SelectAsync("E5");
        await PasteAsync(tab, "ignored", "<table><tr><td style='font-weight:700'>Bold</td><td><script>window.hacked = 1</script><img src=x onerror='window.hacked = 1'>5</td></tr></table>");
        await Expect(tab.Cell("E5")).ToHaveAttributeAsync("data-bold", "");
        await Expect(tab.Cell("F5")).ToHaveTextAsync("5");
        Assert.False(await tab.Page.EvaluateAsync<bool>("() => 'hacked' in window"));

        await tab.SavedAsync();
        Assert.Equal(1200.5, tab.StoredCell("E1")!.Value);
        Assert.Equal("two\nlines", tab.StoredCell("E2")!.Value);
        Assert.Equal(0.25, tab.StoredCell("F1")!.Value);
    }

    [Fact]
    public async Task The_fill_handle_continues_a_series_and_moves_formulas_along()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("D1", "10");
        await tab.TypeAsync("D2", "20");
        await tab.SelectAsync("D1", "D2");
        await tab.Page.Locator("[data-e-sheet-handle]").DragToAsync(tab.Cell("D6"));

        await Expect(tab.Cell("D6")).ToHaveTextAsync("60");

        await tab.TypeAsync("E1", "=D1+1");
        await tab.SelectAsync("E1");
        await tab.Page.Locator("[data-e-sheet-handle]").DragToAsync(tab.Cell("E4"));
        await Expect(tab.Cell("E4")).ToHaveTextAsync("41");
    }

    [Fact]
    public async Task Dragging_a_selection_by_its_edge_moves_it()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("A1", "A2");
        var from = (await tab.Cell("A1").BoundingBoxAsync())!;
        var to = (await tab.Cell("E3").BoundingBoxAsync())!;

        await tab.Page.Mouse.MoveAsync(from.X + 30, from.Y + 1);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(to.X + 30, to.Y + 14, new() { Steps = 5 });
        await tab.Page.Mouse.UpAsync();

        await Expect(tab.Cell("E4")).ToHaveTextAsync("Item 2");
        await Expect(tab.Cell("A2")).ToHaveTextAsync("");
    }

    [Fact]
    public async Task Columns_are_resized_by_dragging_and_panes_freeze()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var edge = (await tab.Root.Locator("[data-e-sheet-head=column][data-column='0'] [data-e-sheet-resize]").BoundingBoxAsync())!;
        await tab.Page.Mouse.MoveAsync(edge.X + 3, edge.Y + 10);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(edge.X + 63, edge.Y + 10, new() { Steps = 4 });
        await tab.Page.Mouse.UpAsync();
        Assert.Equal(160, (await tab.Cell("A1").BoundingBoxAsync())!.Width, 1.0);

        await tab.SelectAsync("B2");
        await RunAsync(tab, "table", "Freeze up to here");
        await tab.Root.Locator("[data-e-sheet-scroll]").EvaluateAsync("e => e.scrollTo(300, 500)");
        await Expect(tab.Cell("A1")).ToBeVisibleAsync();
        await Expect(tab.Cell("A1")).ToHaveTextAsync("Item 1");
        await Expect(tab.Cell("E2")).ToHaveCountAsync(1);

        await tab.SavedAsync();
        var sheet = tab.Stored().Sheets[0];
        Assert.Equal(160, sheet.Columns[0].Width);
        Assert.Equal((1, 1), (sheet.FrozenRows, sheet.FrozenColumns));
    }

    [Fact]
    public async Task Sheets_are_added_renamed_and_deleted()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.GetByRole(AriaRole.Button, new() { Name = "Add sheet" }).ClickAsync();
        await Expect(tab.Page.GetByRole(AriaRole.Tab, new() { Name = "Sheet 3" })).ToHaveAttributeAsync("aria-selected", "true");
        await tab.Page.GetByRole(AriaRole.Tab, new() { Name = "Sheet 3" }).DblClickAsync();
        await tab.Page.GetByLabel("Sheet name").FillAsync("Plans");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.SavedAsync();
        Assert.Equal(["First", "Plans", "Second"], tab.Stored().Sheets.Select(s => s.Name));

        await RunAsync(tab, "file", "Delete sheet");
        await tab.Page.GetByRole(AriaRole.Alertdialog).Or(tab.Page.GetByRole(AriaRole.Dialog)).GetByRole(AriaRole.Button).Last.ClickAsync();
        await Expect(tab.Page.GetByRole(AriaRole.Tab)).ToHaveCountAsync(2);
        await tab.SavedAsync();
        Assert.Equal(["First", "Second"], tab.Stored().Sheets.Select(s => s.Name));
    }

    [Fact]
    public async Task A_csv_file_becomes_a_sheet_and_comes_back_out()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var csv = new StringBuilder("Name;Amount\r\n\"Doe; Jane\";1200.5\r\n=1+1;x\r\n");
        for (var i = 0; i < 1200; i++)
        {
            csv.Append("Row ").Append(i).Append(";").Append(i).Append("\r\n");
        }

        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => RunAsync(tab, "file", "Open a file…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "people.csv", MimeType = "text/csv", Buffer = Encoding.UTF8.GetBytes(csv.ToString()) });

        await Expect(tab.Page.GetByRole(AriaRole.Tab, new() { Name = "people" })).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(tab.Cell("A2")).ToHaveTextAsync("Doe; Jane");
        await Expect(tab.Cell("A3")).ToHaveTextAsync("=1+1");
        await tab.SavedAsync();
        var stored = tab.Stored();
        var sheet = stored.Sheets.Single(s => s.Name == "people");
        Assert.Equal(1203, sheet.RowCount);
        Assert.Equal(1199d, stored.RowsOf(sheet.Id)[^1].Cells[sheet.Columns[1].Id].Value);
        Assert.Null(stored.RowsOf(sheet.Id)[2].Cells[sheet.Columns[0].Id].Formula);

        var download = await tab.Page.RunAndWaitForDownloadAsync(() => RunAsync(tab, "file", "Export as CSV"));
        var lines = await File.ReadAllLinesAsync(await download.PathAsync(), TestContext.Current.CancellationToken);
        Assert.Equal("people.csv", download.SuggestedFilename);
        Assert.Equal(1203, lines.Length);
        Assert.Equal("Doe; Jane,1200.5", lines[1].Replace("\"", "", StringComparison.Ordinal));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_exported_copy_opens_again_with_its_formulas()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("E1", "=Second!A1");
        await tab.SavedAsync();
        var download = await tab.Page.RunAndWaitForDownloadAsync(() => RunAsync(tab, "file", "Export a copy"));
        var bytes = await File.ReadAllBytesAsync(await download.PathAsync(), TestContext.Current.CancellationToken);
        Assert.Equal(2, Workbook.Load(bytes).Sheets.Count);

        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => RunAsync(tab, "file", "Open a file…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "copy.json", MimeType = "application/json", Buffer = bytes });

        await Expect(tab.Page.GetByRole(AriaRole.Tab)).ToHaveCountAsync(4);
        await tab.Page.GetByRole(AriaRole.Tab, new() { Name = "First (2)" }).ClickAsync();
        await Expect(tab.Cell("C20")).ToHaveCountAsync(0);
        await Expect(tab.Cell("C3")).ToHaveTextAsync("6");
        await tab.SelectAsync("E1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("='Second (2)'!A1");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_excel_file_is_turned_away_with_a_way_forward()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => RunAsync(tab, "file", "Open a file…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "book.xlsx", MimeType = "application/octet-stream", Buffer = [1, 2, 3] });

        await Expect(tab.Notice).ToContainTextAsync("Save it as CSV first");
        await Expect(tab.Page.GetByRole(AriaRole.Tab)).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task The_grid_tells_assistive_technology_where_things_are()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var grid = tab.Page.GetByRole(AriaRole.Grid, new() { Name = "Probe" });

        await Expect(grid).ToHaveAttributeAsync("aria-rowcount", "1021");
        await Expect(grid).ToHaveAttributeAsync("aria-colcount", "59");
        await tab.SelectAsync("B2", "C3");
        await Expect(tab.Cell("C3")).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(tab.Cell("B2")).ToHaveAttributeAsync("tabindex", "0");
        await Expect(tab.Root.Locator("[data-e-sheet-cell][tabindex='0']")).ToHaveCountAsync(1);

        await tab.Page.Keyboard.PressAsync("Tab");
        Assert.True(await tab.Page.EvaluateAsync<bool>("() => !document.activeElement.closest('[data-e-sheet-scroll]')"));
    }

    [Fact]
    public async Task The_keyboard_keeps_its_place_while_the_view_scrolls_away()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("B2");
        await tab.Root.Locator("[data-e-sheet-scroll]").EvaluateAsync("e => e.scrollTo(0, 1500)");
        await Expect(tab.Cell("A60")).ToHaveCountAsync(1);
        await Expect(tab.Cell("B2")).ToBeFocusedAsync();

        await tab.Page.Keyboard.PressAsync("ArrowDown");
        await Expect(tab.Cell("B3")).ToBeFocusedAsync();
        await Expect(tab.Cell("B3")).ToBeInViewportAsync();
    }

    [Fact]
    public async Task A_link_waits_for_unsaved_edits()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("D1", "just in time");
        await tab.Page.GetByRole(AriaRole.Link, new() { Name = "Elsewhere" }).ClickAsync();

        await Expect(tab.Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/probe$"));
        Assert.Equal("just in time", tab.StoredCell("D1")!.Value);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_million_rows_load_where_scrolling_stops_and_not_on_the_way()
    {
        var page = await server.OpenAsync("/components/spreadsheet");
        var ledger = page.Locator("[data-e-document=ledger]");
        await Expect(ledger.Locator("[data-e-sheet-cell][aria-colindex='7']").First).ToHaveCountAsync(1);
        var reads = 0;
        page.Request += (_, request) => reads += SpreadsheetPage.IsAction(request, "range") ? 1 : 0;

        await ledger.Locator("[data-e-sheet-scroll]").EvaluateAsync("""
            async e => {
                for (let i = 1; i <= 40; i++) {
                    e.scrollTop = e.scrollHeight / 2 * i / 40;
                    await new Promise(requestAnimationFrame);
                }
            }
            """);

        await Expect(ledger.Locator("[data-e-sheet-row][data-state=loading]")).ToHaveCountAsync(0);
        Assert.InRange(await ledger.Locator("[data-e-sheet-row]").CountAsync(), 10, 60);
        Assert.InRange(reads, 1, 4);
        var entry = await ledger.Locator("[data-e-sheet-row][aria-rowindex]").Last.Locator("[data-e-sheet-cell]").First.TextContentAsync();
        Assert.InRange(int.Parse(entry!), 490000, 510000);
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Blank_rows_go_on_below_the_data_and_can_be_written_in()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var grid = tab.Root.Locator("[data-e-sheet-scroll]");

        await grid.EvaluateAsync("""
            async e => {
                for (let i = 0; i < 5; i++) {
                    e.scrollTop = e.scrollHeight;
                    await new Promise(requestAnimationFrame);
                    await new Promise(requestAnimationFrame);
                }
            }
            """);
        Assert.InRange(await LastRowAsync(grid), 4000, 7000);
        await Expect(grid.Locator("[data-state=loading]")).ToHaveCountAsync(0);

        await grid.EvaluateAsync("e => e.scrollTop = 28 * 2500");
        await tab.TypeAsync("A2505", "Far below");
        await Expect(tab.Cell("A2505")).ToHaveTextAsync("Far below");
        await tab.SavedAsync();
        Assert.Equal(2505, tab.Stored().Sheets[0].RowCount);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Blank_columns_go_on_after_the_data_and_can_be_written_in()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var grid = tab.Root.Locator("[data-e-sheet-scroll]");

        await grid.EvaluateAsync("""
            async e => {
                for (let i = 0; i < 30; i++) {
                    e.scrollLeft = e.scrollWidth;
                    await new Promise(requestAnimationFrame);
                    await new Promise(requestAnimationFrame);
                }
            }
            """);
        await Expect(tab.Root.Locator("[data-e-sheet-layer]")).ToHaveAttributeAsync("aria-colcount", "1001");
        Assert.True(await grid.EvaluateAsync<bool>("""
            e => {
                const last = [...e.querySelectorAll("[data-e-sheet-head=column]")].find(head => head.textContent === "ALL");
                return Math.abs(last.getBoundingClientRect().right - e.getBoundingClientRect().left - e.clientLeft - e.clientWidth) <= 1;
            }
            """));

        await grid.EvaluateAsync("e => e.scrollLeft = 100 * 25");
        await tab.TypeAsync("AC3", "Far right");
        await Expect(tab.Cell("AC3")).ToHaveTextAsync("Far right");
        await tab.SavedAsync();
        Assert.Equal(29, tab.Stored().Sheets[0].Columns.Count);
        Assert.Equal("Far right", tab.StoredCell("AC3")!.Value);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Blank_columns_take_formats_formulas_pastes_and_new_columns()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.SetViewportSizeAsync(1900, 900);

        await tab.TypeAsync("C5", "=SUM(I:I)+J1");
        await tab.TypeAsync("I1", "4");
        await tab.TypeAsync("J1", "5");
        await Expect(tab.Cell("C5")).ToHaveTextAsync("9");

        await tab.SelectAsync("C1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.Root.Locator("[data-e-sheet-scroll]").EvaluateAsync("""
            async e => {
                e.scrollLeft = 500;
                await new Promise(requestAnimationFrame);
                await new Promise(requestAnimationFrame);
            }
            """);
        await tab.SelectAsync("K1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        await Expect(tab.Cell("K1")).ToHaveTextAsync("10");

        await tab.SelectAsync("L2");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+b");
        await Expect(tab.Cell("L2")).ToHaveAttributeAsync("data-bold", "");
        await tab.SavedAsync();
        Assert.Equal(12, tab.Stored().Sheets[0].Columns.Count);

        await tab.SelectAsync("N1");
        await RunAsync(tab, "table", "Insert column left");
        await tab.SavedAsync();
        Assert.Equal(14, tab.Stored().Sheets[0].Columns.Count);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Resizing_a_blank_column_keeps_its_width()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.Page.SetViewportSizeAsync(1900, 900);
        var handle = tab.Root.Locator("[data-e-sheet-head=column][data-column='8'] [data-e-sheet-resize]");

        // Until the view has redrawn for the wider window, the handle is there but clipped, and a press on it goes to the
        // scroll track. Hovering waits for it to be what the pointer hits.
        await handle.HoverAsync();
        var edge = (await handle.BoundingBoxAsync())!;
        var (x, y) = (edge.X + (edge.Width / 2), edge.Y + (edge.Height / 2));
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(x - 30, y, new() { Steps = 4 });
        await tab.Page.Mouse.UpAsync();

        await tab.SavedAsync();
        Assert.Equal(70, tab.Stored().Sheets[0].Columns[8].Width);
        Assert.Equal(70, (await tab.Cell("I1").BoundingBoxAsync())!.Width, 1.0);
    }

    [Fact]
    public async Task Scrolling_stops_with_the_last_row_at_the_bottom_of_the_view()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        var grid = tab.Root.Locator("[data-e-sheet-scroll]");

        await grid.EvaluateAsync("""
            async e => {
                for (let height = 0; height !== e.scrollHeight;) {
                    height = e.scrollHeight;
                    e.scrollTop = height;
                    await new Promise(requestAnimationFrame);
                    await new Promise(requestAnimationFrame);
                }
            }
            """);

        Assert.Equal(100_020, await LastRowAsync(grid));
        var gap = await grid.EvaluateAsync<double>("e => e.getBoundingClientRect().top + e.clientTop + e.clientHeight - Math.max(...[...e.querySelectorAll('[data-e-sheet-row]:not(:has([data-active]))')].map(r => r.getBoundingClientRect().bottom))");
        Assert.InRange(gap, -2, 2);
    }

    [Fact]
    public async Task Rows_on_their_way_are_empty_cells_with_a_wipe_across_them()
    {
        var page = await server.OpenAsync("/probe/spreadsheet?large=true&doc=ledger");
        await Expect(page.Locator("[data-e-sheet-cell]").First).ToBeVisibleAsync();
        var answer = new TaskCompletionSource();
        await page.RouteAsync("**/probe/spreadsheet*", async route =>
        {
            if (SpreadsheetPage.IsAction(route.Request, "range"))
            {
                await answer.Task;
            }

            await route.ContinueAsync();
        });

        var grid = page.Locator("[data-e-sheet-scroll]");
        await grid.EvaluateAsync("e => e.scrollTop = e.scrollHeight / 2");
        var loading = grid.Locator("[data-state=loading]");
        await Expect(loading.First).ToBeVisibleAsync();
        Assert.Equal("", (await loading.First.Locator("[data-e-sheet-cell]").First.TextContentAsync())!);
        Assert.Equal("e-sheet-wipe", await loading.First.EvaluateAsync<string>("e => getComputedStyle(e, '::after').animationName"));

        answer.SetResult();
        await Expect(loading).ToHaveCountAsync(0);
    }

    private static Task<int> LastRowAsync(ILocator grid) =>
        grid.EvaluateAsync<int>("e => Math.max(...[...e.querySelectorAll('[data-e-sheet-row][aria-rowindex]')].map(r => r.ariaRowIndex - 1))");

    [Fact]
    public async Task Without_javascript_the_sheet_is_a_table_with_links_to_the_rest()
    {
        var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync("/components/spreadsheet");
        var ledger = page.Locator("[data-e-document=ledger]");

        await Expect(ledger.GetByRole(AriaRole.Table)).ToBeVisibleAsync();
        await ledger.GetByRole(AriaRole.Link, new() { Name = "Next rows" }).ClickAsync();
        await Expect(page.Locator("[data-e-document=ledger] tbody th").First).ToHaveTextAsync("101");
        await Expect(page.Locator("[data-e-document=budget] tbody th").First).ToHaveTextAsync("1");
    }

    [Fact]
    public async Task A_formula_taken_to_another_sheet_still_means_what_it_meant()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.TypeAsync("E1", "=SUM(Second!A1:A2,B1:B3)");
        await Expect(tab.Cell("E1")).ToHaveTextAsync("6");
        await tab.SelectAsync("E1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=SUM(Second!A1:A2,B1:B3)");

        await tab.SelectAsync("B3", "C3");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.Page.GetByRole(AriaRole.Button, new() { Name = "Add sheet" }).ClickAsync();
        await tab.SelectAsync("B7");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        await Expect(tab.Cell("C7")).ToHaveTextAsync("6");
        await tab.SelectAsync("C7");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=B7*2");

        await tab.Page.GetByRole(AriaRole.Tab, new() { Name = "First" }).ClickAsync();
        await tab.SelectAsync("C4");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+x");
        await tab.Page.GetByRole(AriaRole.Tab, new() { Name = "Sheet 3" }).ClickAsync();
        await tab.SelectAsync("A1");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        await Expect(tab.Cell("A1")).ToHaveTextAsync("8");
        await tab.SelectAsync("A1");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=First!B4*2");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_copied_formula_counts_from_where_its_cell_is_by_then()
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SelectAsync("C5");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.SelectAsync("A2");
        await RunAsync(tab, "table", "Insert row above");
        await Expect(tab.Cell("A6")).ToHaveTextAsync("Item 5");

        await tab.SelectAsync("C7");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");

        await tab.SelectAsync("C7");
        await Expect(tab.FormulaBar).ToHaveValueAsync("=B7*2");
    }
}
