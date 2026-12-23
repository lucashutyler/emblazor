using System.Text;
using static Microsoft.Playwright.Assertions;

namespace Emblazor.BrowserTests;

/// <summary>
/// Drops the files in Fixtures/files onto their tools. What a CSV file, a workbook, a document or a deck becomes is in
/// the .imported file beside it, and set EMBLAZOR_UPDATE_FILE_FIXTURES to this project's Fixtures/files folder to
/// write those. What is said about a file that isn't taken, or not whole, is in its .expected file. The rows the
/// parser reads from a CSV file are in its .expected file too, which the script tests check.
/// </summary>
[Collection(nameof(SampleServer))]
public sealed class FileCorpusTests(SampleServer server)
{
    private static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "files");

    public static TheoryData<string> CsvFiles => [.. FilesIn("", ".imported").Select(name => name[..^".imported".Length])];

    public static TheoryData<string, string> NotTaken => new(
        from pair in new[] { ("damaged", "spreadsheet"), ("damaged", "document"), ("damaged", "presentation"), ("refused", "spreadsheet") }
        from name in FilesIn(pair.Item1, ".expected").Select(name => name[..^".expected".Length])
        select (name, pair.Item2));

    [Theory]
    [MemberData(nameof(CsvFiles))]
    public async Task A_csv_file_dropped_on_the_spreadsheet_becomes_a_sheet(string name)
    {
        var tab = await SpreadsheetPage.OpenAsync(server);

        await ImportSheetsAsync(tab, name, await ReadAsync(name), sheets: 1);

        Compare(name, DescribeImported(tab.Stored()));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_workbook_is_imported_whole_and_loads_back_unchanged_from_its_export()
    {
        const string name = "sheet/two-sheets.json";
        var tab = await SpreadsheetPage.OpenAsync(server);
        await ImportSheetsAsync(tab, name, await ReadAsync(name), sheets: 2);
        var imported = DescribeImported(tab.Stored());
        Compare(name, imported);

        var download = await tab.Page.RunAndWaitForDownloadAsync(async () =>
        {
            await tab.Root.Locator("[data-e-menu-button=file]").ClickAsync();
            await tab.Page.GetByRole(AriaRole.Menuitem, new() { Name = "Export a copy" }).ClickAsync();
        });
        var exported = await File.ReadAllBytesAsync(await download.PathAsync(), TestContext.Current.CancellationToken);
        var again = await SpreadsheetPage.OpenAsync(server);
        // The export holds the probe's own two sheets too, which come in under the next free names.
        await DropFileAsync(again.Page, "[data-e-sheet-cell]", "copy.json", exported);
        await Expect(again.Page.GetByRole(AriaRole.Tab)).ToHaveCountAsync(6, new() { Timeout = 10000 });
        await again.SavedAsync();

        Assert.Equal(imported, DescribeImported(again.Stored(), "First (2)", "Second (2)"));
        await again.NoErrorsAsync();
    }

    [Fact]
    public async Task What_a_sheet_cannot_hold_is_said_to_be_left_out()
    {
        const string name = "dropped/too-many-columns.csv";
        var tab = await SpreadsheetPage.OpenAsync(server);

        await DropFileAsync(tab.Page, "[data-e-sheet-cell]", Path.GetFileName(name), await ReadAsync(name));

        await Expect(tab.Notice).ToContainTextAsync(await ExpectedAsync(name), new() { Timeout = 15000 });
    }

    [Theory]
    [InlineData("document/notes.md")]
    [InlineData("document/page.html")]
    [InlineData("document/letter.txt")]
    public async Task A_file_dropped_on_the_document_becomes_blocks(string name)
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.SavedAsync();
        var before = tab.Stored().Blocks.Count;

        await DropFileAsync(tab.Page, "[data-e-slot=surface] > :last-child", Path.GetFileName(name), await ReadAsync(name));
        await Expect(tab.Root).Not.ToHaveAttributeAsync("data-state", "saved");
        await tab.SavedAsync();

        Compare(name, string.Concat(tab.Stored().Blocks.Select(ClipboardCorpusTests.Describe)));
        Assert.True(tab.Stored().Blocks.Count > before);
        Assert.True(await tab.Page.EvaluateAsync<bool>("window.hit === undefined"));
    }

    [Fact]
    public async Task A_deck_file_dropped_on_a_slide_adds_its_slides()
    {
        const string name = "deck/two.slides.json";
        var tab = await PresentationPage.OpenAsync(server);
        await tab.SavedAsync();

        await DropFileAsync(tab.Page, "[data-e-deck-canvas]", Path.GetFileName(name), await ReadAsync(name));
        await Expect(tab.Slides).ToHaveCountAsync(5);
        var slides = await tab.SavedAsync();

        Compare(name, string.Concat(slides.Skip(1).Take(2).Select(slide =>
            $"slide {slide.Background} {slide.Notes}".TrimEnd() + "\n" + string.Concat(slide.Elements.Select(e =>
                $"{e.Kind} {e.Box.X:0},{e.Box.Y:0} {e.Box.Width:0}x{e.Box.Height:0} {ClipboardCorpusTests.Json(e.Style)}".TrimEnd() + "\n" + string.Concat(e.Text?.Select(ClipboardCorpusTests.Describe) ?? []))))));
    }

    [Theory]
    [MemberData(nameof(NotTaken))]
    public async Task A_file_that_is_not_taken_changes_nothing_and_says_why(string name, string tool)
    {
        var page = await server.OpenAsync("/probe");
        await page.GotoReadyAsync($"/probe/{tool}?doc={Guid.NewGuid():N}");
        var root = page.Locator("[data-e-document]");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });

        await DropFileAsync(page, Target(tool), Path.GetFileName(name), await ReadAsync(name));

        await Expect(root.Locator("[data-e-slot=notice]")).ToContainTextAsync(await ExpectedAsync(name));
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
    }

    // Made in the page, so that a large one doesn't have to travel through Playwright.
    [Theory]
    [InlineData("spreadsheet", 101)]
    [InlineData("document", 11)]
    [InlineData("presentation", 11)]
    public async Task An_oversized_file_is_not_opened(string tool, int megabytes)
    {
        var page = await server.OpenAsync("/probe");
        await page.GotoReadyAsync($"/probe/{tool}?doc={Guid.NewGuid():N}");
        var root = page.Locator("[data-e-document]");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });

        await DropFileAsync(page, Target(tool), tool == "presentation" ? "huge.json" : "huge.txt", [], megabytes);

        await Expect(root.Locator("[data-e-slot=notice]")).ToContainTextAsync("too large to open");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
    }

    [Theory]
    [InlineData("document", "[data-e-slot=surface] img")]
    [InlineData("presentation", "[data-e-slot=stage] img")]
    public async Task A_picture_dropped_on_a_tool_is_uploaded(string tool, string picture)
    {
        var page = await server.OpenAsync("/probe");
        await page.GotoReadyAsync($"/probe/{tool}?doc={Guid.NewGuid():N}");
        await Expect(page.Locator("[data-e-document]")).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        await DropFileAsync(page, tool == "document" ? "[data-e-slot=surface] > :last-child" : Target(tool), "dot.png", png, type: "image/png");

        await Expect(page.Locator(picture)).ToHaveCountAsync(1);
    }

    private static string Target(string tool) => tool switch
    {
        "spreadsheet" => "[data-e-sheet-cell]",
        "document" => "[data-e-slot=surface] > *",
        _ => "[data-e-deck-canvas]",
    };

    private static Task DropFileAsync(IPage page, string target, string name, byte[] content, int megabytes = 0, string type = "") => page.Locator(target).First.EvaluateAsync("""
        (element, [name, content, megabytes, type]) => {
            const bytes = megabytes ? new Uint8Array(megabytes * 1024 * 1024) : Uint8Array.from(atob(content), c => c.charCodeAt(0));
            const data = new DataTransfer();
            data.items.add(new File([bytes], name, { type }));
            const { left, top, width, height } = element.getBoundingClientRect();
            for (const kind of ['dragover', 'drop']) {
                element.dispatchEvent(new DragEvent(kind, { dataTransfer: data, bubbles: true, cancelable: true, clientX: left + width / 2, clientY: top + height / 2 }));
            }
        }
        """, new object[] { name, Convert.ToBase64String(content), megabytes, type });

    private static async Task ImportSheetsAsync(SpreadsheetPage tab, string name, byte[] content, int sheets)
    {
        await DropFileAsync(tab.Page, "[data-e-sheet-cell]", Path.GetFileName(name), content);
        await Expect(tab.Page.GetByRole(AriaRole.Tab)).ToHaveCountAsync(2 + sheets, new() { Timeout = 10000 });
        await Expect(tab.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 10000 });
        await tab.Page.SettleAsync();
        await tab.SavedAsync();
    }

    /// <summary>The sheets an import added, with formulas naming sheets by name, since ids are new each time.</summary>
    private static string DescribeImported(Workbook workbook, params string[] alsoLeftOut)
    {
        var lines = new StringBuilder();
        foreach (var sheet in workbook.Sheets.Where(s => s.Name is not ("First" or "Second") && !alsoLeftOut.Contains(s.Name)))
        {
            var columns = sheet.Columns.Select((column, i) => column.Width is { } width ? $" {Letters(i)}={width}" : "");
            lines.Append(FormattableString.Invariant($"{sheet.Name}: {sheet.Columns.Count} columns, {sheet.RowCount} rows, frozen {sheet.FrozenRows}/{sheet.FrozenColumns}{string.Concat(columns)}\n"));
            foreach (var (row, y) in workbook.RowsOf(sheet.Id).Select((row, y) => (row, y)))
            {
                if (row.Height is { } height)
                {
                    lines.Append(FormattableString.Invariant($"row {y + 1} height {height}\n"));
                }

                foreach (var (column, x) in sheet.Columns.Select((column, x) => (column, x)))
                {
                    if (row.Cells.GetValueOrDefault(column.Id) is not { } cell)
                    {
                        continue;
                    }

                    var value = cell.Value is string text ? $"\"{text.Replace("\n", "\\n", StringComparison.Ordinal)}\"" : FormattableString.Invariant($"{cell.Value}");
                    var formula = workbook.Sheets.Aggregate(cell.Formula ?? "", (f, other) => f.Replace($"{{{other.Id}!", $"{{{other.Name.Replace(" (2)", "", StringComparison.Ordinal)}!", StringComparison.Ordinal));
                    lines.Append(string.Join(' ', new[] { $"{Letters(x)}{y + 1}", value, formula, cell.Error, ClipboardCorpusTests.Json(cell.Format) }.Where(part => !string.IsNullOrEmpty(part)))).Append('\n');
                }
            }
        }

        return lines.ToString();
    }

    private static string Letters(int column) => column < 26 ? $"{(char)('A' + column)}" : Letters((column / 26) - 1) + Letters(column % 26);

    private static IEnumerable<string> FilesIn(string folder, string extension) => Directory.GetFiles(Path.Combine(Fixtures, folder), $"*{extension}")
        .Select(path => Path.Combine(folder, Path.GetFileName(path)).Replace('\\', '/'))
        .Order(StringComparer.Ordinal);

    private static Task<byte[]> ReadAsync(string name) => File.ReadAllBytesAsync(Path.Combine(Fixtures, name), TestContext.Current.CancellationToken);

    private static async Task<string> ExpectedAsync(string name) => (await File.ReadAllTextAsync(Path.Combine(Fixtures, $"{name}.expected"), TestContext.Current.CancellationToken)).Trim();

    private static void Compare(string name, string actual)
    {
        if (Environment.GetEnvironmentVariable("EMBLAZOR_UPDATE_FILE_FIXTURES") is { Length: > 0 } folder)
        {
            File.WriteAllText(Path.Combine(folder, $"{name}.imported"), actual);
            return;
        }

        Assert.Equal(File.ReadAllText(Path.Combine(Fixtures, $"{name}.imported")), actual);
    }
}
