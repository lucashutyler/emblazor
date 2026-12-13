using KindlingUI.Binding;

namespace KindlingUI.Tests;

public sealed class ValueConverterTests
{
    [Theory]
    [InlineData("42", typeof(int), 42)]
    [InlineData("-7", typeof(long), -7L)]
    [InlineData("true", typeof(bool), true)]
    [InlineData("on", typeof(bool), true)]
    [InlineData("OnLeave", typeof(Status), Status.OnLeave)]
    public void Converts_invariant_input(string input, Type type, object expected)
    {
        Assert.True(ValueConverter.TryConvert(input, type, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("4.2", typeof(int))]
    [InlineData("abc", typeof(decimal))]
    [InlineData("1,5", typeof(decimal))]
    [InlineData("99", typeof(Status))]
    [InlineData("", typeof(int))]
    [InlineData("NaN", typeof(double))]
    [InlineData("2024-13-01", typeof(DateOnly))]
    public void Rejects_values_that_do_not_convert_cleanly(string input, Type type) =>
        Assert.False(ValueConverter.TryConvert(input, type, out _));

    [Fact]
    public void Empty_input_is_null_for_nullable_types()
    {
        Assert.True(ValueConverter.TryConvert("", typeof(int?), out var value));
        Assert.Null(value);
    }

    [Fact]
    public void Dates_round_trip_through_input_values()
    {
        var date = new DateOnly(2024, 2, 29);

        Assert.True(ValueConverter.TryConvert(ValueConverter.ToInputValue(date), typeof(DateOnly), out var value));
        Assert.Equal(date, value);
    }
}
