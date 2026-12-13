namespace KindlingUI;

public sealed record TooltipClasses
{
    /// <summary>The wrapper around the anchor.</summary>
    public string? Root { get; init; }

    /// <summary>The tooltip bubble. It has <c>data-placement</c> (<c>top</c>, <c>bottom</c>, <c>start</c> or <c>end</c>).</summary>
    public string? Content { get; init; }

    internal static readonly TooltipClasses Default = new()
    {
        Root = "k-tooltip",
        Content = "k-tooltip__content",
    };

    internal static readonly TooltipClasses Bootstrap = new()
    {
        Root = "",
        Content = "k-bs-tooltip rounded-2 px-2 py-1 small border-0 shadow-sm",
    };

    internal static readonly TooltipClasses Tailwind = new()
    {
        Root = "",
        Content = "max-w-xs rounded-md bg-zinc-900 px-2.5 py-1.5 text-xs text-white shadow-md dark:bg-zinc-100 dark:text-zinc-900",
    };

    internal static readonly TooltipClasses Shadcn = new()
    {
        Root = "",
        Content = "max-w-xs rounded-md bg-foreground px-3 py-1.5 text-xs text-balance text-background",
    };
}

public partial record KindlingTheme
{
    public TooltipClasses Tooltip { get; init; } = new();
}
