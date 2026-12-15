using System.Globalization;
using System.Text.RegularExpressions;

namespace KindlingUI;

/// <summary>A cell as text, for the table shown without JavaScript. The browser's <c>format.js</c> follows the same rules.</summary>
internal static class SheetCellText
{
    public static string Format(SheetCell? cell, CultureInfo culture) => cell switch
    {
        null => "",
        { Error: { } error } => error,
        { Value: bool value } => value ? "TRUE" : "FALSE",
        { Value: double number } => Format(number, cell.Format, culture),
        { Value: string text } => text,
        _ => "",
    };

    private static string Format(double number, SheetCellFormat? format, CultureInfo culture) => format?.Number switch
    {
        SheetNumberFormat.Number => number.ToString("N" + (format.Decimals ?? 2), culture),
        SheetNumberFormat.Currency => number.ToString("C" + format.Decimals, culture),
        SheetNumberFormat.Percent => number.ToString("P" + (format.Decimals ?? 0), culture),
        SheetNumberFormat.Date when number is > 0 and < 2958466 => FormatDate(DateTime.FromOADate(number), culture),
        _ when format?.Decimals is { } decimals => number.ToString("F" + decimals, culture),
        _ => number.ToString(double.IsInteger(number) || Math.Abs(number) >= 1e10 ? "G15" : "G10", culture),
    };

    // Some calendars, such as Saudi Arabia's, cover less than two centuries and can't write other dates.
    private static string FormatDate(DateTime date, CultureInfo culture)
    {
        var calendar = culture.DateTimeFormat.Calendar;
        return date.ToString("d", date >= calendar.MinSupportedDateTime && date <= calendar.MaxSupportedDateTime ? culture : CultureInfo.InvariantCulture);
    }
}

/// <summary>The rows that stored formulas refer to, so their positions can be sent along.</summary>
internal static partial class FormulaReferences
{
    public static IEnumerable<(string Sheet, string Row)> RowsIn(IEnumerable<SheetCell> cells, string ownSheet) =>
        from formula in cells.Select(c => c.Formula).OfType<string>()
        from Match match in Reference().Matches(formula)
        where match.Groups["row"].Value != "*"
        select (match.Groups["sheet"].Success ? match.Groups["sheet"].Value : ownSheet, match.Groups["row"].Value);

    /// <summary><c>{column.row}</c>, with <c>$</c> before a fixed part, <c>sheet!</c> in front for another sheet and <c>*</c> for a whole column.</summary>
    [GeneratedRegex(@"\{(?:(?<sheet>[A-Za-z0-9_-]+)!)?\$?[A-Za-z0-9_-]+\.\$?(?<row>[A-Za-z0-9_-]+|\*)\}")]
    private static partial Regex Reference();
}
