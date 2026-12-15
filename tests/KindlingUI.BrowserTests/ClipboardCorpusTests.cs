using System.Text;
using static Microsoft.Playwright.Assertions;

namespace KindlingUI.BrowserTests;

/// <summary>
/// Pastes every payload in Fixtures/clipboard into its tool and compares what is saved with the .expected file beside
/// it. Set KINDLING_UPDATE_FIXTURES to this project's Fixtures/clipboard folder to write those files, then read what
/// changed before committing it.
/// </summary>
[Collection(nameof(SampleServer))]
public sealed class ClipboardCorpusTests(SampleServer server)
{
    private static readonly string Fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "clipboard");

    public static TheoryData<string> Payloads(string tool) =>
        [.. Directory.GetFiles(Path.Combine(Fixtures, tool), "*.txt").Select(path => Path.GetFileNameWithoutExtension(path)!).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Payloads), "sheet")]
    public async Task A_range_is_pasted_into_the_spreadsheet(string source)
    {
        var tab = await SpreadsheetPage.OpenAsync(server);
        await tab.SavedAsync();
        await tab.Page.GetByRole(AriaRole.Tab, new() { Name = "Second" }).ClickAsync();
        await tab.SelectAsync("A3");

        await PasteAsync(tab.Page, "sheet", source);
        await Expect(tab.Root).Not.ToHaveAttributeAsync("data-state", "saved");
        await tab.SavedAsync();

        Compare("sheet", source, Describe(tab.Stored()));
        await ExpectNothingRanAsync(tab.Page);
    }

    [Theory]
    [MemberData(nameof(Payloads), "document")]
    public async Task Rich_text_is_pasted_into_the_document(string source)
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.SavedAsync();
        await tab.CaretAsync("Title", 0, "Item two", 8);

        await PasteAsync(tab.Page, "document", source);
        await Expect(tab.Root).Not.ToHaveAttributeAsync("data-state", "saved");
        await tab.SavedAsync();

        Compare("document", source, string.Concat(tab.Stored().Blocks.Select(Describe)));
        await ExpectNothingRanAsync(tab.Page);
    }

    [Theory]
    [MemberData(nameof(Payloads), "deck")]
    public async Task Slide_content_is_pasted_onto_a_slide(string source)
    {
        var tab = await PresentationPage.OpenAsync(server);
        await tab.SavedAsync();
        await tab.Slides.Nth(2).ClickAsync();

        await PasteAsync(tab.Page, "deck", source);
        await Expect(tab.Elements).ToHaveCountAsync(1);
        var slides = await tab.SavedAsync();

        Compare("deck", source, string.Concat(slides[2].Elements.Select(e => $"{e.Kind} {e.Box.Width:0}x{e.Box.Height:0}\n{string.Concat(e.Text?.Select(Describe) ?? [])}")));
        await ExpectNothingRanAsync(tab.Page);
    }

    [Fact]
    public async Task Cells_copied_from_the_spreadsheet_become_a_table_elsewhere()
    {
        var sheet = await SpreadsheetPage.OpenAsync(server);
        await sheet.SavedAsync();
        await sheet.SelectAsync("A1", "C2");
        var copied = await CopyAsync(sheet.Page);

        var document = await DocumentPage.OpenAsync(server);
        await document.SavedAsync();
        await DropAsync(document.Block("Second paragraph."), copied);
        await Expect(document.Surface.Locator("table")).ToContainTextAsync("Item 2");
        await document.SavedAsync();
        var table = document.Stored().Blocks.Single(b => b.Kind == BlockKind.Table).Table!;
        Assert.Equal(["Item 2", "2", "4"], table.Rows[1].Select(DocumentPage.TextOf));

        var deck = await PresentationPage.OpenAsync(server);
        await deck.SavedAsync();
        await deck.Slides.Nth(2).ClickAsync();
        await DropAsync(deck.Canvas, copied);
        await Expect(deck.Elements).ToHaveCountAsync(1);
        Assert.Equal(BlockKind.Table, (await deck.SavedAsync())[2].Elements[0].Text![0].Kind);
    }

    [Fact]
    public async Task Text_from_a_document_lands_where_it_is_dropped_in_the_other_tools()
    {
        var document = await DocumentPage.OpenAsync(server);
        await document.SavedAsync();
        await document.CaretAsync("First paragraph.", 0, "Second paragraph.", 17);
        var copied = await CopyAsync(document.Page);

        var sheet = await SpreadsheetPage.OpenAsync(server);
        await sheet.SavedAsync();
        await DropAsync(sheet.Cell("E5"), copied);
        await Expect(sheet.Cell("E6")).ToHaveTextAsync("Second paragraph.");
        await sheet.SavedAsync();
        Assert.Equal("First paragraph.", sheet.StoredCell("E5")!.Value);

        var deck = await PresentationPage.OpenAsync(server);
        await deck.SavedAsync();
        await deck.Slides.Nth(2).ClickAsync();
        await DropAsync(deck.Canvas, copied);
        await Expect(deck.Elements).ToHaveCountAsync(1);
        Assert.Equal("First paragraph.|Second paragraph.", PresentationPage.TextOf((await deck.SavedAsync())[2].Elements[0]));
    }

    [Theory]
    [InlineData("a-picture.csv", "/probe/spreadsheet")]
    [InlineData("cut-short.json", "/probe/spreadsheet")]
    [InlineData("another-tool.json", "/probe/spreadsheet")]
    [InlineData("a-picture.csv", "/probe/document")]
    [InlineData("cut-short.json", "/probe/presentation")]
    [InlineData("another-tool.json", "/probe/presentation")]
    public async Task A_damaged_file_changes_nothing_and_says_so(string name, string path)
    {
        var content = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "files", name), TestContext.Current.CancellationToken);

        var root = await OpenFileAsync(path, name, content);

        await Expect(root.Locator("[data-k-slot=notice]")).ToContainTextAsync("couldn't be read");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
    }

    [Theory]
    [InlineData("/probe/spreadsheet", 101)]
    [InlineData("/probe/document", 11)]
    [InlineData("/probe/presentation", 11)]
    public async Task An_oversized_file_is_not_opened(string path, int megabytes)
    {
        var root = await OpenFileAsync(path, "huge.csv", [], megabytes);

        await Expect(root.Locator("[data-k-slot=notice]")).ToContainTextAsync("too large to open");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
    }

    private async Task<ILocator> OpenFileAsync(string path, string name, byte[] content, int megabytes = 0)
    {
        var page = await server.OpenAsync("/probe");
        await page.GotoAsync($"{path}?doc={Guid.NewGuid():N}");
        var root = page.Locator("[data-k-document]");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
        await page.ClickAsync(path.EndsWith("presentation", StringComparison.Ordinal) ? "[data-k-menu-button=slide]" : "[data-k-menu-button=file]");
        // The file is made in the page, so a large one doesn't have to travel through Playwright.
        await page.EvaluateAsync("""
            ([name, content, megabytes]) => {
                HTMLInputElement.prototype.click = function () {
                    const bytes = megabytes ? new Uint8Array(megabytes * 1024 * 1024) : Uint8Array.from(atob(content), c => c.charCodeAt(0));
                    const data = new DataTransfer();
                    data.items.add(new File([bytes], name));
                    this.files = data.files;
                    this.dispatchEvent(new Event('change', { bubbles: true }));
                };
            }
            """, new object[] { name, Convert.ToBase64String(content), megabytes });
        await page.GetByRole(AriaRole.Menuitem, new() { NameRegex = new("^Open a") }).ClickAsync();
        return root;
    }

    private static Task<string[]> CopyAsync(IPage page) => page.EvaluateAsync<string[]>("""
        () => {
            const data = new DataTransfer();
            document.activeElement.dispatchEvent(new ClipboardEvent('copy', { clipboardData: data, bubbles: true, cancelable: true }));
            return [data.getData('text/plain'), data.getData('text/html')];
        }
        """);

    private static Task DropAsync(ILocator target, string[] copied) => target.EvaluateAsync("""
        (element, [text, html]) => {
            const { left, top, width, height } = element.getBoundingClientRect();
            const data = new DataTransfer();
            data.setData('text/plain', text);
            data.setData('text/html', html);
            for (const type of ['dragover', 'drop']) {
                element.dispatchEvent(new DragEvent(type, { dataTransfer: data, bubbles: true, cancelable: true, clientX: left + width / 2, clientY: top + height / 2 }));
            }
        }
        """, copied);

    private static async Task PasteAsync(IPage page, string tool, string source)
    {
        var html = Path.Combine(Fixtures, tool, $"{source}.html");
        await page.EvaluateAsync("""
            ([text, html]) => {
                const data = new DataTransfer();
                data.setData('text/plain', text);
                if (html) data.setData('text/html', html);
                document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
            }
            """, new[] { await File.ReadAllTextAsync(Path.Combine(Fixtures, tool, $"{source}.txt")), File.Exists(html) ? await File.ReadAllTextAsync(html) : "" });
    }

    private async Task ExpectNothingRanAsync(IPage page)
    {
        Assert.True(await page.EvaluateAsync<bool>("window.hit === undefined"));
        Assert.Empty(server.ErrorsOn(page));
    }

    private static void Compare(string tool, string source, string actual)
    {
        if (Environment.GetEnvironmentVariable("KINDLING_UPDATE_FIXTURES") is { Length: > 0 } folder)
        {
            File.WriteAllText(Path.Combine(folder, tool, $"{source}.expected"), actual);
            return;
        }

        Assert.Equal(File.ReadAllText(Path.Combine(Fixtures, tool, $"{source}.expected")), actual);
    }

    private static string Describe(Workbook workbook)
    {
        var sheet = workbook.Sheets[1];
        var lines = new StringBuilder();
        var rows = workbook.RowsOf(sheet.Id);
        for (var row = 2; row < rows.Count; row++)
        {
            for (var column = 0; column < sheet.Columns.Count; column++)
            {
                if (rows[row].Cells.GetValueOrDefault(sheet.Columns[column].Id) is { } cell)
                {
                    var value = cell.Value is string text ? $"\"{text.Replace("\n", "\\n", StringComparison.Ordinal)}\"" : FormattableString.Invariant($"{cell.Value}");
                    lines.Append(FormattableString.Invariant($"{(char)('A' + column)}{row + 1} {value}{(cell.Formula is null ? "" : " (formula)")} {Json(cell.Format)}").TrimEnd()).Append('\n');
                }
            }
        }

        return lines.ToString();
    }

    private static string Describe(DocumentBlock block)
    {
        var facts = new List<string> { block.Kind.ToString() };
        facts.AddRange(new[] { block.Level?.ToString(), block.List?.ToString(), block.Checked is { } done ? done ? "done" : "to do" : null, block.Align?.ToString() }.OfType<string>());
        var line = string.Join(' ', facts) + ":";
        if (block.Image is { } image)
        {
            line += $" {image.Source} \"{image.Alt}\" {image.Width}";
        }

        line += $" {Describe(block.Text)}";
        return line.TrimEnd() + "\n" + string.Concat(block.Table?.Rows.Select(row => $"  | {string.Join(" | ", row.Select(Describe))} |\n") ?? []) + (block.Table?.Header == true ? "  (header row)\n" : "");
    }

    private static string Describe(IReadOnlyList<TextRun>? runs) =>
        string.Concat(runs?.Select(run => Json(run with { Text = "" }) is { Length: > 0 } marks ? $"[{run.Text} {marks}]" : run.Text) ?? []).Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>The properties that are set, as "bold align:right".</summary>
    private static string Json(object? value) => value is null ? "" : string.Join(' ', value.GetType().GetProperties()
        .Select(property => (property.Name, Value: property.GetValue(value)))
        .Where(property => property.Value is not (null or false or ""))
        .Select(property => property.Value is true ? property.Name.ToLowerInvariant() : $"{property.Name.ToLowerInvariant()}:{property.Value}"));
}
