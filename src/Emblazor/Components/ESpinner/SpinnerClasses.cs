namespace Emblazor;

public sealed record SpinnerClasses
{
    public string? Root { get; init; }

    /// <summary>The spinning element. It also gets the size slot.</summary>
    public string? Indicator { get; init; }
    public string? Small { get; init; }
    public string? Medium { get; init; }
    public string? Large { get; init; }

    /// <summary>The slot for one size.</summary>
    public string? Size(SpinnerSize size) => size switch
    {
        SpinnerSize.Small => Small,
        SpinnerSize.Large => Large,
        _ => Medium,
    };

    internal static readonly SpinnerClasses Default = new()
    {
        Root = "e-spinner-root",
        Indicator = "e-spinner",
        Small = "e-spinner--sm",
        Medium = "",
        Large = "e-spinner--lg",
    };

    internal static readonly SpinnerClasses Bootstrap = new()
    {
        Root = "d-inline-flex align-items-center",
        Indicator = "spinner-border",
        Small = "spinner-border-sm",
        Medium = "",
        Large = "e-bs-spinner-lg",
    };

    internal static readonly SpinnerClasses Tailwind = new()
    {
        Root = "inline-flex items-center",
        Indicator = "animate-spin motion-reduce:animate-[spin_1.6s_linear_infinite] rounded-full border-2 border-current border-e-transparent",
        Small = "size-4",
        Medium = "size-6",
        Large = "size-10",
    };

    internal static readonly SpinnerClasses Shadcn = new()
    {
        Root = "inline-flex items-center",
        Indicator = "animate-spin motion-reduce:animate-[spin_1.6s_linear_infinite] rounded-full border-2 border-current border-e-transparent",
        Small = "size-4",
        Medium = "size-6",
        Large = "size-10",
    };
}

public partial record EmblazorTheme
{
    public SpinnerClasses Spinner { get; init; } = new();
}
