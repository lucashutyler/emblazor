using System.Globalization;

namespace Emblazor;

/// <summary>
/// A local date and time input (<c>type="datetime-local"</c>) bound to a <see cref="DateTime"/> or
/// <see cref="DateTimeOffset"/>, or a nullable form of one. It shows minutes, so seconds aren't kept. The input
/// has no time zone: a DateTimeOffset shows its own clock time and reads back in the server's time zone.
/// </summary>
public sealed class EDateTimeField<TValue> : EDateFieldBase<TValue>
{
    private const string Format = "yyyy-MM-ddTHH:mm";
    private static readonly string[] Formats = [Format, "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF"];
    private static readonly Type[] Types = [typeof(DateTime), typeof(DateTimeOffset)];

    /// <summary>The earliest date and time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both.</summary>
    [Parameter] public DateTime? Min { get; set; }

    /// <summary>The latest date and time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both.</summary>
    [Parameter] public DateTime? Max { get; set; }

    private protected override string ComponentName => "EDateTimeField";

    private protected override string InputType => "datetime-local";

    private protected override string[] PostedFormats => Formats;

    private protected override Type[] SupportedTypes => Types;

    private protected override string? MinText => Min?.ToString(Format, CultureInfo.InvariantCulture);

    private protected override string? MaxText => Max?.ToString(Format, CultureInfo.InvariantCulture);

    protected override string? FormatValue(TValue? value) => value switch
    {
        DateTime dateTime => dateTime.ToString(Format, CultureInfo.InvariantCulture),
        DateTimeOffset offset => offset.ToString(Format, CultureInfo.InvariantCulture),
        _ => null,
    };
}
