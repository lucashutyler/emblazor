using System.Globalization;
using System.Text.RegularExpressions;

namespace Emblazor;

/// <summary>
/// What a filter term means for a number or date column: the values it names, read in the current culture. The
/// query of a paged grid and the browser's filtering of loaded rows follow the same rules, see
/// docs/decisions/0022-grid-filter-terms.md.
/// </summary>
internal static partial class GridFilterTerm
{
    public readonly record struct Range(IComparable Low, IComparable High, bool IncludesHigh)
    {
        public bool Contains(object? value) =>
            value is not null && Low.CompareTo(value) <= 0 && High.CompareTo(value) >= (IncludesHigh ? 0 : 1);
    }

    public static bool IsNumber(Type type) => !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;

    public static bool IsDate(Type type) => type == typeof(DateOnly) || type == typeof(DateTime) || type == typeof(DateTimeOffset);

    /// <summary>
    /// The values <paramref name="term"/> names, none when it isn't a value of the type, or null for types
    /// that aren't filtered this way. <paramref name="type"/> isn't nullable.
    /// </summary>
    public static IReadOnlyList<Range>? Parse(string term, Type type, string? format) =>
        IsNumber(type) ? Numbers(term, type, format)
        : IsDate(type) ? Dates(term, type, format)
        : null;

    /// <summary>The value as the number format shows it, when the format rounds it.</summary>
    public static decimal? Shown(object? value, string? format)
    {
        if (value is not (decimal or double or float) || DecimalsShown(format) is not { } decimals)
        {
            return null;
        }

        var number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        return Math.Round(number, decimals, MidpointRounding.AwayFromZero);
    }

    // For a percentage, the digits are those of the hundredfold value.
    private static int? DecimalsShown(string? format)
    {
        if (format is null || StandardFormat().Match(format) is not { Success: true } match)
        {
            return null;
        }

        var numbers = CultureInfo.CurrentCulture.NumberFormat;
        var kind = char.ToUpperInvariant(match.Groups["kind"].Value[0]);
        var digits = match.Groups["digits"].Value is { Length: > 0 } text
            ? int.Parse(text, CultureInfo.InvariantCulture)
            : kind switch { 'C' => numbers.CurrencyDecimalDigits, 'P' => numbers.PercentDecimalDigits, _ => numbers.NumberDecimalDigits };
        return Math.Min(digits + (kind == 'P' ? 2 : 0), 20);
    }

    private static Range[] Numbers(string term, Type type, string? format)
    {
        if (!TryReadNumber(term, out var number))
        {
            return [];
        }

        var exact = Converted(number, type) is { } value ? new Range(value, value, IncludesHigh: true) : (Range?)null;
        if ((type != typeof(decimal) && type != typeof(double) && type != typeof(float)) || DecimalsShown(format) is not { } decimals
            || Math.Round(number, decimals) != number)
        {
            return exact is null ? [] : [exact.Value];
        }

        var half = new decimal(5, 0, 0, false, (byte)Math.Min(decimals + 1, 28));
        var rounded = new Range(Converted(number - half, type)!, Converted(number + half, type)!, IncludesHigh: false);
        return exact is null ? [rounded] : [exact.Value, rounded];
    }

    private static bool TryReadNumber(string term, out decimal number)
    {
        var numbers = CultureInfo.CurrentCulture.NumberFormat;
        var text = term.Trim();
        var percent = text.Contains(numbers.PercentSymbol, StringComparison.Ordinal);
        if (percent)
        {
            text = text.Replace(numbers.PercentSymbol, "", StringComparison.Ordinal).Trim();
        }

        // Some cultures group digits with a kind of space that nobody types.
        if (string.IsNullOrWhiteSpace(numbers.NumberGroupSeparator))
        {
            text = Whitespace().Replace(text, "");
        }

        if (!decimal.TryParse(text, NumberStyles.Currency, CultureInfo.CurrentCulture, out number))
        {
            return false;
        }

        number = percent ? number / 100 : number;
        return true;
    }

    private static IComparable? Converted(decimal number, Type type)
    {
        try
        {
            var converted = (IComparable)Convert.ChangeType(number, type, CultureInfo.InvariantCulture);
            var isWhole = type != typeof(decimal) && type != typeof(double) && type != typeof(float);
            return isWhole && decimal.Truncate(number) != number ? null : converted;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    // A date without a time names the whole day; with one, the minute or second written.
    private static Range[] Dates(string term, Type type, string? format)
    {
        const DateTimeStyles Styles = DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault;
        var culture = CultureInfo.CurrentCulture;
        if (!(format is { Length: > 1 } && DateTime.TryParseExact(term, format, culture, Styles, out var start))
            && !DateTime.TryParse(term, culture, Styles, out start))
        {
            return [];
        }

        var hasTime = term.Contains(':', StringComparison.Ordinal);
        var length = !hasTime ? TimeSpan.FromDays(1) : start.Second == 0 ? TimeSpan.FromMinutes(1) : TimeSpan.FromSeconds(1);
        if (start.Year == 1 || start > DateTime.MaxValue - TimeSpan.FromDays(2))
        {
            return [];
        }

        if (type == typeof(DateOnly))
        {
            var day = DateOnly.FromDateTime(start);
            return hasTime ? [] : [new Range(day, day, IncludesHigh: true)];
        }

        return type == typeof(DateTime)
            ? [new Range(start, start + length, IncludesHigh: false)]
            : [new Range(new DateTimeOffset(start), new DateTimeOffset(start + length), IncludesHigh: false)];
    }

    [GeneratedRegex(@"^(?<kind>[CcNnFfPp])(?<digits>\d{0,2})$")]
    private static partial Regex StandardFormat();

    [GeneratedRegex(@"\s")]
    private static partial Regex Whitespace();
}
