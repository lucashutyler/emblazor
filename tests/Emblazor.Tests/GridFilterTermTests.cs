using System.Globalization;
using System.Linq.Expressions;

namespace Emblazor.Tests;

public sealed class GridFilterTermTests
{
    private sealed record Line(int Id, decimal Price, DateTime At, DateOnly On, double Share, int Count, bool Paid);

    private static readonly Line[] Lines =
    [
        new(1, 1.50m, new DateTime(2024, 3, 1, 14, 30, 0), new DateOnly(2024, 3, 1), 0.5, 12, true),
        new(2, 1234.4m, new DateTime(2024, 3, 2), new DateOnly(2024, 1, 3), 0.123, 1200, false),
    ];

    private static int[] Filter<TValue>(string culture, Expression<Func<Line, TValue>> field, string term, string? format = null)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            return GridExpressions.Filter(Lines.AsQueryable(), field, term, new EmblazorStrings(), format).Select(l => l.Id).ToArray();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("de-DE", "1,50", new[] { 1 })]
    [InlineData("de-DE", "1.234,40 €", new[] { 2 })]
    [InlineData("en-US", "$1,234.40", new[] { 2 })]
    [InlineData("fr-FR", "1 234,4", new[] { 2 })]
    [InlineData("en-US", "1.2.3", new int[0])]
    public void Numbers_are_read_in_the_current_culture(string culture, string term, int[] expected) =>
        Assert.Equal(expected, Filter(culture, l => l.Price, term));

    [Fact]
    public void A_number_the_format_rounds_to_the_term_matches()
    {
        Assert.Equal([2], Filter("en-US", l => l.Price, "$1,234", "C0"));
        Assert.Empty(Filter("en-US", l => l.Price, "1234"));
        Assert.Equal([1], Filter("en-US", l => l.Share, "50%", "P0"));
        Assert.Equal([2], Filter("en-US", l => l.Share, "12%", "P0"));
    }

    [Fact]
    public void Whole_numbers_match_whole_values_only()
    {
        Assert.Equal([1], Filter("en-US", l => l.Count, "12"));
        Assert.Empty(Filter("en-US", l => l.Count, "12.5"));
    }

    [Theory]
    [InlineData("de-DE", "01.03.2024", new[] { 1 })]
    [InlineData("en-US", "3/1/2024", new[] { 1 })]
    [InlineData("de-DE", "2024-03-01", new[] { 1 })]
    public void Dates_are_read_in_the_current_culture(string culture, string term, int[] expected) =>
        Assert.Equal(expected, Filter(culture, l => l.On, term));

    [Fact]
    public void A_date_names_the_whole_day_and_a_time_narrows_it()
    {
        Assert.Equal([1], Filter("de-DE", l => l.At, "01.03.2024"));
        Assert.Equal([1], Filter("de-DE", l => l.At, "01.03.2024 14:30"));
        Assert.Empty(Filter("de-DE", l => l.At, "01.03.2024 14:31"));
    }

    [Fact]
    public void Dates_are_read_with_the_columns_format() => Assert.Equal([1], Filter("en-US", l => l.On, "01 Mar 2024", "dd MMM yyyy"));

    [Fact]
    public void Yes_and_no_match_anywhere_as_they_do_in_loaded_rows()
    {
        Assert.Equal([1], Filter("en-US", l => l.Paid, "es"));
        Assert.Equal([2], Filter("en-US", l => l.Paid, "o"));
    }
}
