namespace Emblazor;

/// <summary>The slots of <see cref="EDateField{TValue}"/>, <see cref="EDateTimeField{TValue}"/> and <see cref="ETimeField{TValue}"/>.</summary>
public sealed record DateFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Input { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly DateFieldClasses Default = new()
    {
    };

    internal static readonly DateFieldClasses Bootstrap = new()
    {
    };

    internal static readonly DateFieldClasses Tailwind = new()
    {
    };

    internal static readonly DateFieldClasses Shadcn = new()
    {
    };
}

public partial record EmblazorTheme
{
    public DateFieldClasses DateField { get; init; } = new();
}
