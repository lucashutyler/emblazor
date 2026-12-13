using System.Globalization;
using KindlingUI.Binding;

namespace KindlingUI.Tests;

public sealed class IntlNumberFormatTests
{
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");

    [Theory]
    [InlineData("C0", typeof(decimal), """{"locale":"en-US","style":"currency","currency":"USD","minimumFractionDigits":0,"maximumFractionDigits":0}""")]
    [InlineData("C", typeof(decimal), """{"locale":"en-US","style":"currency","currency":"USD","minimumFractionDigits":2,"maximumFractionDigits":2}""")]
    [InlineData("n1", typeof(double), """{"locale":"en-US","minimumFractionDigits":1,"maximumFractionDigits":1}""")]
    [InlineData("F2", typeof(decimal), """{"locale":"en-US","useGrouping":false,"minimumFractionDigits":2,"maximumFractionDigits":2}""")]
    [InlineData("P0", typeof(double), """{"locale":"en-US","style":"percent","minimumFractionDigits":0,"maximumFractionDigits":0}""")]
    [InlineData("D6", typeof(int), """{"locale":"en-US","useGrouping":false,"minimumIntegerDigits":6,"maximumFractionDigits":0}""")]
    public void Standard_formats_become_matching_Intl_options(string format, Type type, string expected) =>
        Assert.Equal(expected, IntlNumberFormat.For(format, type, UnitedStates));

    [Theory]
    [InlineData(null, typeof(decimal))]
    [InlineData("$#,##0,K", typeof(decimal))]
    [InlineData("0.00", typeof(decimal))]
    [InlineData("E2", typeof(double))]
    [InlineData("D6", typeof(decimal))]
    [InlineData("D30", typeof(long))]
    public void Formats_without_a_faithful_translation_get_none(string? format, Type type) =>
        Assert.Null(IntlNumberFormat.For(format, type, UnitedStates));

    [Fact]
    public void Currency_needs_a_culture_with_a_region_and_that_region_s_symbol()
    {
        var renamed = (CultureInfo)UnitedStates.Clone();
        renamed.NumberFormat.CurrencySymbol = "€";

        Assert.Null(IntlNumberFormat.For("C0", typeof(decimal), CultureInfo.InvariantCulture));
        Assert.Null(IntlNumberFormat.For("C0", typeof(decimal), CultureInfo.GetCultureInfo("en")));
        Assert.Null(IntlNumberFormat.For("C0", typeof(decimal), renamed));
    }
}
