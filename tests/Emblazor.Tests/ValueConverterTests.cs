using System.ComponentModel;
using System.Globalization;
using Emblazor.Binding;

namespace Emblazor.Tests;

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

    [Theory]
    [InlineData("P-7", typeof(ParsableId))]
    [InlineData("T-7", typeof(ConvertibleId))]
    [InlineData("T-7", typeof(ConvertibleId?))]
    public void Strongly_typed_ids_round_trip(string input, Type type)
    {
        Assert.True(ValueConverter.TryConvert(input, type, out var value));
        Assert.Equal(input, ValueConverter.ToInputValue(value));
    }

    [Theory]
    [InlineData("7", typeof(ParsableId))]
    [InlineData("T-x", typeof(ConvertibleId))]
    [InlineData("8", typeof(Access))]
    [InlineData("Read, Delete", typeof(Access))]
    public void Rejects_what_a_custom_type_or_flags_enum_cannot_hold(string input, Type type) =>
        Assert.False(ValueConverter.TryConvert(input, type, out _));

    [Theory]
    [InlineData("Read, Write", Access.Read | Access.Write)]
    [InlineData("3", Access.Read | Access.Write)]
    [InlineData("0", (Access)0)]
    public void Converts_combinations_of_flags(string input, Access expected)
    {
        Assert.True(ValueConverter.TryConvert(input, typeof(Access), out var value));
        Assert.Equal(expected, value);
        Assert.True(ValueConverter.TryConvert(ValueConverter.ToInputValue(expected), typeof(Access), out var again));
        Assert.Equal(expected, again);
    }

    [Flags]
    public enum Access
    {
        Read = 1,
        Write = 2,
    }

    public readonly record struct ParsableId(int Number) : IParsable<ParsableId>
    {
        public override string ToString() => $"P-{Number}";

        public static ParsableId Parse(string s, IFormatProvider? provider) =>
            TryParse(s, provider, out var id) ? id : throw new FormatException();

        public static bool TryParse(string? s, IFormatProvider? provider, out ParsableId result)
        {
            result = default;
            if (s?.StartsWith("P-", StringComparison.Ordinal) != true || !int.TryParse(s[2..], out var number))
            {
                return false;
            }

            result = new(number);
            return true;
        }
    }

    [TypeConverter(typeof(ConvertibleIdConverter))]
    public readonly record struct ConvertibleId(int Number);

    public sealed class ConvertibleIdConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            new ConvertibleId(int.Parse(((string)value)[2..], CultureInfo.InvariantCulture));

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            value is ConvertibleId id ? $"T-{id.Number}" : base.ConvertTo(context, culture, value, destinationType);
    }
}
