namespace Emblazor;

public sealed record ChipClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? Remove { get; init; }

    internal static readonly ChipClasses Default = new()
    {
        Root = "e-chip",
        Label = "e-chip__label",
        Remove = "e-chip__remove",
    };

    internal static readonly ChipClasses Bootstrap = new()
    {
        Root = "badge rounded-pill bg-body-secondary text-body border fw-normal d-inline-flex align-items-center gap-1",
        Label = "",
        Remove = "btn-close",
    };

    internal static readonly ChipClasses Tailwind = new()
    {
        Root = "inline-flex h-7 items-center gap-1 rounded-full border border-zinc-200 bg-zinc-100 px-2.5 text-sm text-zinc-800 dark:border-zinc-700 dark:bg-zinc-800 dark:text-zinc-100",
        Label = "truncate",
        Remove = "-me-1 inline-flex size-6 shrink-0 cursor-pointer disabled:opacity-50 disabled:cursor-default items-center justify-center rounded-full text-xs text-zinc-500 hover:bg-zinc-200 hover:text-zinc-900 focus-visible:outline-2 focus-visible:outline-blue-600 dark:hover:bg-zinc-700 dark:hover:text-zinc-100",
    };

    internal static readonly ChipClasses Shadcn = new()
    {
        Root = "inline-flex h-7 items-center gap-1 rounded-full border bg-secondary px-2.5 text-sm text-secondary-foreground",
        Label = "truncate",
        Remove = "-me-1 inline-flex size-6 shrink-0 cursor-pointer disabled:opacity-50 disabled:cursor-default items-center justify-center rounded-full text-xs text-muted-foreground focus-visible:outline-hidden hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50",
    };
}

public partial record EmblazorTheme
{
    public ChipClasses Chip { get; init; } = new();
}
