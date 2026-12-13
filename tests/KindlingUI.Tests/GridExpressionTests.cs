namespace KindlingUI.Tests;

public sealed class GridExpressionTests
{
    private static readonly KindlingStrings Strings = new();

    private static int[] Filter<TValue>(System.Linq.Expressions.Expression<Func<Person, TValue>> field, string term) =>
        GridExpressions.Filter(Person.Many(), field, term, Strings).Select(p => p.Id).ToArray();

    [Fact]
    public void Text_filters_match_anywhere_ignoring_case() => Assert.Equal([2], Filter(p => p.Name, "RAC"));

    [Fact]
    public void Enum_filters_match_display_names() => Assert.Equal([2], Filter(p => p.Status, "leave"));

    [Fact]
    public void Number_filters_match_exact_values() => Assert.Equal([3], Filter(p => p.Salary, "200"));

    [Fact]
    public void Terms_that_do_not_convert_match_nothing() => Assert.Empty(Filter(p => p.Salary, "lots"));

    [Fact]
    public void Date_filters_match_iso_dates() => Assert.Equal([1], Filter(p => p.Hired, "2020-01-02"));

    [Fact]
    public void Sorting_uses_the_property_type_not_its_text()
    {
        var sorted = GridExpressions.Sort(Person.Many(), (System.Linq.Expressions.Expression<Func<Person, decimal>>)(p => p.Salary), descending: true, thenBy: false);

        Assert.Equal([1, 3, 2], sorted.Select(p => p.Id));
    }

    [Fact]
    public void Boxed_keys_are_unboxed_so_providers_sort_by_the_real_type()
    {
        System.Linq.Expressions.Expression<Func<Person, object>> key = p => p.Id;

        Assert.Equal(typeof(int), GridExpressions.Unboxed(key).ReturnType);
    }
}
