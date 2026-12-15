using KindlingUI.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace KindlingUI.BrowserTests;

/// <summary>A tab on the spreadsheet probe, which shows 20 rows of "Item n", n and =Bn*2 over a document of its own.</summary>
public sealed class SpreadsheetPage(SampleServer server, IPage page, string document)
{
    public IPage Page => page;

    public ILocator Root => page.Locator("[data-k=spreadsheet]");

    public ILocator Status => Root.Locator("[data-k-slot=status]");

    public ILocator Notice => Root.Locator("[data-k-slot=notice]");

    public ILocator FormulaBar => Root.Locator("[data-k-slot=formula]");

    public ILocator Editor => Root.Locator("[data-k-sheet-editor]");

    public static async Task<SpreadsheetPage> OpenAsync(SampleServer server, string? document = null, string? editor = null)
    {
        document ??= Guid.NewGuid().ToString("N");
        var page = await server.OpenAsync("/probe");
        var opened = new SpreadsheetPage(server, page, document);
        await page.GotoAsync($"/probe/spreadsheet?doc={document}&editor={editor}");
        await Assertions.Expect(opened.Cell("A1")).ToHaveTextAsync("Item 1");
        return opened;
    }

    public Task<SpreadsheetPage> OpenAnotherAsync(string editor) => OpenAsync(server, document, editor);

    /// <summary>The cell shown at an address such as B2.</summary>
    public ILocator Cell(string address)
    {
        var column = address[0] - 'A' + 2;
        var row = int.Parse(address[1..]) + 1;
        return Root.Locator($"[data-k-sheet-row][aria-rowindex='{row}'] > [data-k-sheet-cell][aria-colindex='{column}']");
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

    public Workbook Stored() => Workbook.Load(server.Services.GetRequiredService<DocumentStore>().Read(document, SampleDocuments.SmallSheet));

    /// <summary>The stored cell at an address on the first sheet.</summary>
    public SheetCell? StoredCell(string address)
    {
        var workbook = Stored();
        var sheet = workbook.Sheets[0];
        var row = int.Parse(address[1..]) - 1;
        return row < sheet.RowCount ? workbook.RowsOf(sheet.Id)[row].Cells.GetValueOrDefault(sheet.Columns[address[0] - 'A'].Id) : null;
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
        await page.WaitForTimeoutAsync(50);
        Assert.Empty(server.ErrorsOn(page));
    }
}
