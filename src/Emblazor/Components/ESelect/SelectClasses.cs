namespace Emblazor;

public sealed record SelectClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Input { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly SelectClasses Default = new()
    {
    };

    internal static readonly SelectClasses Bootstrap = new()
    {
    };

    internal static readonly SelectClasses Tailwind = new()
    {
    };

    internal static readonly SelectClasses Shadcn = new()
    {
    };
}

public partial record EmblazorTheme
{
    public SelectClasses Select { get; init; } = new();
}
