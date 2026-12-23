namespace Emblazor;

public sealed record NumericFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Group { get; init; }
    public string? Adornment { get; init; }
    public string? Input { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly NumericFieldClasses Default = new()
    {
    };

    internal static readonly NumericFieldClasses Bootstrap = new()
    {
    };

    internal static readonly NumericFieldClasses Tailwind = new()
    {
    };

    internal static readonly NumericFieldClasses Shadcn = new()
    {
    };
}

public partial record EmblazorTheme
{
    public NumericFieldClasses NumericField { get; init; } = new();
}
