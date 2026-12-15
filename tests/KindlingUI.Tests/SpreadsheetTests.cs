using System.Globalization;
using System.Text.Json;

namespace KindlingUI.Tests;

public sealed class SpreadsheetTests : KindlingTestContext
{
    private readonly Workbook _workbook = new();

    public SpreadsheetTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        _workbook.AddSheet("Budget", [["Rent", 1200.5], ["<script>", true], ["Total", "=SUM(B1:B1)"]], columns: 3);
        _workbook.AddSheet("Long", Enumerable.Range(1, 250).Select(i => new object?[] { i }), columns: 30);
    }

    private IRenderedComponent<KSpreadsheet> RenderSheet(Action<ComponentParameterCollectionBuilder<KSpreadsheet>>? more = null, bool canSave = true) => Render<KSpreadsheet>(p =>
    {
        p.Add(s => s.DocumentId, "doc").Add(s => s.DocumentProvider, _ => Task.FromResult<IWorkbookStore>(_workbook));
        if (canSave)
        {
            p.Add(s => s.OnSave, (WorkbookChanges _) => { });
        }

        more?.Invoke(p);
    });

    [Fact]
    public void The_first_sheet_is_a_table_with_headers_before_any_script_runs()
    {
        var table = RenderSheet().Find("[data-k-slot=static] table");

        Assert.Equal(["A", "B", "C"], table.QuerySelectorAll("thead th[scope=col]").Select(th => th.TextContent));
        Assert.Equal(["1", "2", "3"], table.QuerySelectorAll("tbody th[scope=row]").Select(th => th.TextContent));
        Assert.Equal(["Rent", "1200.5", ""], table.QuerySelectorAll("tbody tr:first-child td").Select(td => td.TextContent));
        Assert.Equal("right", table.QuerySelector("tbody tr:first-child td:nth-of-type(2)")!.GetAttribute("data-align"));
        Assert.Empty(table.QuerySelectorAll("script"));
    }

    [Fact]
    public void Other_sheets_and_ranges_are_links()
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/books?sheet=s2&row=101&keep=1");

        var sheet = RenderSheet();

        Assert.Equal("101", sheet.Find("tbody th").TextContent);
        Assert.Equal("page", sheet.FindAll("nav a")[1].GetAttribute("aria-current"));
        var links = sheet.FindAll("[data-k-slot=static] a").ToDictionary(a => a.TextContent, a => a.GetAttribute("href")!);
        Assert.Contains("row=201", links["Next rows"], StringComparison.Ordinal);
        Assert.Contains("keep=1", links["Next rows"], StringComparison.Ordinal);
        Assert.DoesNotContain("row=", links["Previous rows"], StringComparison.Ordinal);
        Assert.Contains("col=27", links["Next columns"], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("?sheet=nope&row=-4&col=x")]
    [InlineData("?row=99999999999999999999")]
    [InlineData("?row=5000")]
    public void A_place_that_does_not_exist_shows_one_that_does(string query)
    {
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/books" + query);

        Assert.NotEmpty(RenderSheet().FindAll("tbody tr"));
    }

    [Fact]
    public void The_embedded_data_is_encoded_text_with_the_range_and_its_references()
    {
        var sheet = RenderSheet();

        var data = JsonDocument.Parse(sheet.Find("[data-k-slot=data]").TextContent).RootElement;
        Assert.Equal(3, data.GetProperty("rows").GetArrayLength());
        Assert.Equal(0, data.GetProperty("positions").GetProperty("s1").GetProperty("r1").GetInt32());
        Assert.Equal(2, data.GetProperty("sheets").GetArrayLength());
        Assert.DoesNotContain("<script>", sheet.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_save_handler_there_is_nothing_to_edit_with()
    {
        var sheet = RenderSheet(canSave: false);

        Assert.NotNull(sheet.Find("[data-k=spreadsheet]").GetAttribute("data-k-readonly"));
        Assert.Empty(sheet.FindAll("[data-k-slot=toolbar]"));
        Assert.NotNull(sheet.Find("[data-k-slot=formula]").GetAttribute("readonly"));
    }

    [Fact]
    public void Instance_classes_are_added_to_the_themes()
    {
        var sheet = RenderSheet(p => p.Add(s => s.Class, "mine").Add(s => s.Classes, new SpreadsheetClasses { Cell = "tight", Editor = new EditorClasses { Button = "flat" } }));

        Assert.Equal("k-editor mine", sheet.Find("[data-k=spreadsheet]").ClassName);
        Assert.Equal("k-sheet__cell tight", sheet.Find("tbody td").ClassName);
        Assert.Contains("k-sheet__cell tight", sheet.Find("[data-k=spreadsheet]").GetAttribute("data-k-classes"), StringComparison.Ordinal);
        Assert.Equal("k-editor__button flat", sheet.Find("[data-k-command=undo]").ClassName);
    }

    [Fact]
    public void A_workbook_without_sheets_says_what_to_do() =>
        Assert.Contains("AddSheet", Assert.Throws<InvalidOperationException>(() => Render<KSpreadsheet>(p => p
            .Add(s => s.DocumentId, "doc").Add(s => s.DocumentProvider, _ => Task.FromResult<IWorkbookStore>(new Workbook())))).Message, StringComparison.Ordinal);
}
