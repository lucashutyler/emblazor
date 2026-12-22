using System.Globalization;

namespace Emblazor;

/// <summary>
/// A time-of-day input (<c>type="time"</c>) bound to a <see cref="TimeOnly"/> or <see cref="TimeSpan"/>, or a
/// nullable form of one. It shows minutes, so seconds aren't kept.
/// </summary>
public sealed class ETimeField<TValue> : EDateFieldBase<TValue>
{
    private const string Format = "HH:mm";
    private static readonly string[] Formats = [Format, "HH:mm:ss", "HH:mm:ss.FFFFFFF"];
    private static readonly Type[] Types = [typeof(TimeOnly), typeof(TimeSpan)];

    /// <summary>The earliest time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both.</summary>
    [Parameter] public TimeOnly? Min { get; set; }

    /// <summary>The latest time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both.</summary>
    [Parameter] public TimeOnly? Max { get; set; }

    private protected override string ComponentName => "ETimeField";

    private protected override string InputType => "time";

    private protected override string[] PostedFormats => Formats;

    private protected override Type[] SupportedTypes => Types;

    private protected override string? MinText => Min?.ToString(Format, CultureInfo.InvariantCulture);

    private protected override string? MaxText => Max?.ToString(Format, CultureInfo.InvariantCulture);

    protected override string? FormatValue(TValue? value) => value switch
    {
        TimeOnly time => time.ToString(Format, CultureInfo.InvariantCulture),
        TimeSpan span => span.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
        _ => null,
    };
}
