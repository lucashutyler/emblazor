namespace Emblazor;

public sealed record TextFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Group { get; init; }
    public string? Adornment { get; init; }
    public string? Input { get; init; }
    public string? Textarea { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly TextFieldClasses Default = new()
    {
    };

    internal static readonly TextFieldClasses Bootstrap = new()
    {
    };

    internal static readonly TextFieldClasses Tailwind = new()
    {
    };

    internal static readonly TextFieldClasses Shadcn = new()
    {
    };
}

public partial record EmblazorTheme
{
    public TextFieldClasses TextField { get; init; } = new();
}
