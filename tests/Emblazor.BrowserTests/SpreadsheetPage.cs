using Emblazor.TestHost;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.BrowserTests;

/// <summary>A tab on the spreadsheet probe, which shows 20 rows of "Item n", n and =Bn*2 over a document of its own.</summary>
public sealed class SpreadsheetPage(SampleServer server, IPage page, string document)
{
    public IPage Page => page;

    public ILocator Root => page.Locator("[data-e=spreadsheet]");

    public ILocator Status => Root.Locator("[data-e-slot=status]");

    public ILocator Notice => Root.Locator("[data-e-slot=notice]");

    public ILocator FormulaBar => Root.Locator("[data-e-slot=formula]");

    public ILocator Editor => Root.Locator("[data-e-sheet-editor]");

    public static async Task<SpreadsheetPage> OpenAsync(SampleServer server, string? document = null, string? editor = null)
    {
        document ??= Guid.NewGuid().ToString("N");
        var page = await server.OpenAsync("/probe");
        var opened = new SpreadsheetPage(server, page, document);
        await page.GotoReadyAsync($"/probe/spreadsheet?doc={document}&editor={editor}");
        await Assertions.Expect(opened.Cell("A1")).ToHaveTextAsync("Item 1");
        await Assertions.Expect(opened.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });
        return opened;
    }

    public Task<SpreadsheetPage> OpenAnotherAsync(string editor) => OpenAsync(server, document, editor);

    /// <summary>The cell shown at an address such as B2.</summary>
    public ILocator Cell(string address)
    {
        var (column, row) = Parse(address);
        return Root.Locator($"[data-e-sheet-row][aria-rowindex='{row + 2}'] > [data-e-sheet-cell][aria-colindex='{column + 2}']");
    }

    public async Task SelectAsync(string from, string? to = null)
    {
        await Cell(from).ClickAsync();
        if (to is not null)
        {
            await Cell(to).ClickAsync(new() { Modifiers = [KeyboardModifier.Shift] });
        }
    }

    public async Task TypeAsync(string address, string text)
    {
        await SelectAsync(address);
        await page.Keyboard.TypeAsync(text);
        await page.Keyboard.PressAsync("Enter");
    }

    public Task SavedAsync() => Assertions.Expect(Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 10000 });

    public Workbook Stored() => Workbook.Load(server.Data.Documents.Read(document, TestDocuments.SmallSheet));

    /// <summary>The stored cell at an address on the first sheet.</summary>
    public SheetCell? StoredCell(string address)
    {
        var workbook = Stored();
        var sheet = workbook.Sheets[0];
        var (column, row) = Parse(address);
        return row < sheet.RowCount && column < sheet.Columns.Count ? workbook.RowsOf(sheet.Id)[row].Cells.GetValueOrDefault(sheet.Columns[column].Id) : null;
    }

    private static (int Column, int Row) Parse(string address)
    {
        var letters = address.TakeWhile(char.IsLetter).ToArray();
        return (letters.Aggregate(0, (index, letter) => (index * 26) + letter - 'A' + 1) - 1, int.Parse(address[letters.Length..]) - 1);
    }

    /// <summary>Counts the actions of a type this tab sends from now on.</summary>
    public async Task<Func<int>> CountAsync(string action)
    {
        var count = 0;
        await page.RouteAsync("**/probe/spreadsheet*", route =>
        {
            if (IsAction(route.Request, action))
            {
                Interlocked.Increment(ref count);
            }

            return route.ContinueAsync();
        });
        return () => Volatile.Read(ref count);
    }

    public static bool IsAction(IRequest request, string action) =>
        request.Method == "POST" && request.PostDataBuffer is { } body && System.Text.Encoding.UTF8.GetString(body).Contains($"\r\n\r\n{action}\r\n", StringComparison.Ordinal);

    public async Task NoErrorsAsync()
    {
        await page.SettleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }
}
