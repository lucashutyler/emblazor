using System.Globalization;
using Emblazor.Tests.Fixtures;

namespace Emblazor.Tests;

/// <summary>Every converter test again, with a comma as the culture's decimal separator.</summary>
public sealed class CommaDecimalValueConverterTests : ValueConverterTests
{
    public CommaDecimalValueConverterTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

    [Fact]
    public void These_tests_run_with_a_comma_decimal_culture() => Assert.Equal("1,5", 1.5.ToString(CultureInfo.CurrentCulture));
}

public sealed class CommaDecimalFormattingTests : EmblazorTestContext
{
    public CommaDecimalFormattingTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

    public sealed record Part(int Id, decimal Price, double Weight, DateOnly Made);

    private static readonly Part[] Parts = [new(1, 1234.5m, 0.25, new DateOnly(2026, 3, 4))];

    [Fact]
    public void Grid_cells_show_the_culture_and_keep_their_data_values_invariant()
    {
        var grid = Render<EGrid<Part>>(p => p
            .Add(g => g.Items, Parts.AsQueryable())
            .Add(g => g.ItemKey, part => part.Id)
            .Add(g => g.OnRowUpdated, _ => { })
            .AddChildContent<EColumn<Part, decimal>>(c => c.Add(x => x.Property, part => part.Price).Add(x => x.Format, "N2").Add(x => x.Editable, true).Add(x => x.Sortable, true))
            .AddChildContent<EColumn<Part, double>>(c => c.Add(x => x.Property, part => part.Weight).Add(x => x.Sortable, true))
            .AddChildContent<EColumn<Part, DateOnly>>(c => c.Add(x => x.Property, part => part.Made).Add(x => x.Sortable, true)));

        var price = grid.Find("td[data-e-col=Price]");
        Assert.Contains("1.234,50", price.TextContent);
        Assert.Equal("1234.5", price.GetAttribute("data-e-value"));
        Assert.Equal("1234.5", price.GetAttribute("data-e-sort"));
        Assert.Equal("0.25", grid.Find("td[data-e-col=Weight]").GetAttribute("data-e-sort"));
        Assert.Equal("2026-03-04", grid.Find("td[data-e-col=Made]").GetAttribute("data-e-sort"));
        Assert.Contains("04.03.2026", grid.Find("td[data-e-col=Made]").TextContent);
    }

    [Fact]
    public void Numeric_and_date_inputs_take_invariant_values()
    {
        var number = Render<ENumericField<decimal>>(p => p.Add(f => f.Name, "price").Add(f => f.Value, 1234.5m).Add(f => f.Min, 0.5));
        var date = Render<EDateField<DateOnly>>(p => p.Add(f => f.Name, "made").Add(f => f.Value, new DateOnly(2026, 3, 4)));

        Assert.Equal("1234.5", number.Find("input").GetAttribute("value"));
        Assert.Equal("0.5", number.Find("input").GetAttribute("min"));
        Assert.Equal("2026-03-04", date.Find("input").GetAttribute("value"));
    }
}
