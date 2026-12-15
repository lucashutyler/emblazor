using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KindlingUI.Binding;

/// <summary>
/// Translates a standard .NET numeric format string into <c>Intl.NumberFormat</c> options, so the browser can show an
/// edited number the way the server will before its answer arrives, or without one in a static preview. Custom formats
/// have no faithful translation and get none: the browser then shows the number as entered.
/// </summary>
internal static partial class IntlNumberFormat
{
    // Intl.NumberFormat accepts at most 21 minimum integer digits and 100 fraction digits.
    private const int MaxIntegerDigits = 21;

    public static string? For(string? format, Type numberType, CultureInfo culture)
    {
        var match = format is null ? null : StandardFormat().Match(format);
        if (match is not { Success: true } || culture.IsNeutralCulture || culture.Name.Length == 0)
        {
            return null;
        }

        int? precision = match.Groups["precision"].Length > 0 ? int.Parse(match.Groups["precision"].Value, CultureInfo.InvariantCulture) : null;
        var numbers = culture.NumberFormat;
        var options = new Dictionary<string, object> { ["locale"] = culture.Name };
        switch (char.ToUpperInvariant(match.Groups["kind"].Value[0]))
        {
            case 'C':
                if (CurrencyOf(culture) is not { } currency)
                {
                    return null;
                }

                options["style"] = "currency";
                options["currency"] = currency;
                AddFractionDigits(options, precision ?? numbers.CurrencyDecimalDigits);
                break;
            case 'N':
                AddFractionDigits(options, precision ?? numbers.NumberDecimalDigits);
                break;
            case 'F':
                options["useGrouping"] = false;
                AddFractionDigits(options, precision ?? numbers.NumberDecimalDigits);
                break;
            case 'P':
                options["style"] = "percent";
                AddFractionDigits(options, precision ?? numbers.PercentDecimalDigits);
                break;
            case 'D' when IsInteger(numberType) && precision is null or <= MaxIntegerDigits:
                options["useGrouping"] = false;
                options["minimumIntegerDigits"] = Math.Max(precision ?? 1, 1);
                options["maximumFractionDigits"] = 0;
                break;
            default:
                return null;
        }

        return JsonSerializer.Serialize(options);
    }

    private static void AddFractionDigits(Dictionary<string, object> options, int digits)
    {
        options["minimumFractionDigits"] = digits;
        options["maximumFractionDigits"] = digits;
    }

    // Intl needs an ISO currency code. When the app has changed the culture's symbol, the region's code would show
    // a different currency than the server does, so there's no translation.
    internal static string? CurrencyOf(CultureInfo culture)
    {
        RegionInfo region;
        try
        {
            region = new RegionInfo(culture.Name);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return region.CurrencySymbol == culture.NumberFormat.CurrencySymbol ? region.ISOCurrencySymbol : null;
    }

    private static bool IsInteger(Type type) => Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64;

    [GeneratedRegex("^(?<kind>[CcNnFfPpDd])(?<precision>[0-9]{0,2})$")]
    private static partial Regex StandardFormat();
}
