using System.Globalization;
using System.Text.Json;

namespace Emblazor.Tests;

public sealed class LocalizationTests : EmblazorTestContext
{
    public sealed record Row(int Number);

    [Theory]
    [InlineData("en-US", "Close")]
    [InlineData("de-DE", "Schließen")]
    public void Built_in_text_follows_the_requests_UI_culture(string culture, string close)
    {
        Services.Configure<EmblazorOptions>(options => options.StringsFor = requested =>
            requested.TwoLetterISOLanguageName == "de" ? new() { Close = "Schließen" } : new());
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var dialog = Render<EDialog>(p => p.Add(d => d.Name, "settings").Add(d => d.Title, "Settings"));

            Assert.Equal(close, dialog.Find("button[command=close]").GetAttribute("aria-label"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void The_runtime_gets_the_strings_and_the_formatting_culture()
    {
        Services.Configure<EmblazorOptions>(options => options.Strings = new() { Required = "Pflichtfeld", Kilobytes = "{0} Ko" });

        var spinner = Render<ESpinner>();
        var strings = JsonDocument.Parse(spinner.Find("[data-e-strings]").GetAttribute("data-e-strings")!).RootElement;

        Assert.Equal("Pflichtfeld", strings.GetProperty("required").GetString());
        Assert.Equal("{0} Ko", strings.GetProperty("sizeUnits")[1].GetString());
        Assert.Equal(CultureInfo.CurrentCulture.Name, strings.GetProperty("culture").GetString());
    }

    [Theory]
    [InlineData(0, "0 rows")]
    [InlineData(1, "1 row")]
    [InlineData(2, "2 rows")]
    public void A_grid_of_one_row_says_row(int count, string summary)
    {
        var grid = Render<EGrid<Row>>(p => p
            .Add(g => g.Items, Enumerable.Range(0, count).Select(n => new Row(n)).AsQueryable())
            .AddChildContent<EColumn<Row, int>>(c => c.Add(x => x.Property, row => row.Number)));

        Assert.Equal(summary, grid.Find("[data-e-summary]").TextContent);
    }

    [Fact]
    public void A_charts_axis_abbreviations_come_from_the_strings()
    {
        Services.Configure<EmblazorOptions>(options => options.Strings = new() { Millions = "{0} Mio." });

        var chart = Render<EChart<int>>(p => p
            .Add(c => c.Items, new[] { 1, 2 })
            .Add(c => c.Label, n => n.ToString(CultureInfo.InvariantCulture))
            .Add(c => c.Title, "Sales")
            .AddChildContent<EChartSeries<int, double>>(s => s.Add(x => x.Title, "Sales").Add(x => x.Value, n => n * 2_000_000d)));

        Assert.Contains("4 Mio.", chart.Markup);
    }
}
