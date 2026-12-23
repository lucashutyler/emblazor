namespace Emblazor;

/// <summary>
/// Slots of <see cref="ETabs"/>. The selected tab has <c>data-selected</c>, a disabled one
/// <c>aria-disabled="true"</c>; unselected panels are <c>hidden</c>.
/// </summary>
public sealed record TabsClasses
{
    public string? Root { get; init; }

    /// <summary>The tab list.</summary>
    public string? List { get; init; }

    public string? Tab { get; init; }

    public string? Panel { get; init; }

    internal static readonly TabsClasses Default = new()
    {
        Root = "e-tabs",
        List = "e-tabs__list",
        Tab = "e-tabs__tab",
        Panel = "e-tabs__panel",
    };

    internal static readonly TabsClasses Bootstrap = new()
    {
        Root = "e-bs-tabs",
        List = "nav nav-tabs",
        Tab = "nav-link",
        Panel = "pt-3",
    };

    internal static readonly TabsClasses Tailwind = new()
    {
        Root = "grid gap-4",
        List = "flex flex-wrap gap-1 border-b border-zinc-200 dark:border-zinc-800",
        Tab = "-mb-px inline-flex items-center gap-2 whitespace-nowrap border-b-2 border-transparent px-3 py-2 text-sm font-medium text-zinc-500 transition-colors hover:text-zinc-900 focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-blue-600 data-[selected]:border-blue-600 data-[selected]:text-zinc-900 aria-disabled:pointer-events-none aria-disabled:opacity-50 dark:text-zinc-400 dark:hover:text-zinc-100 dark:data-[selected]:border-blue-500 dark:data-[selected]:text-zinc-100",
        Panel = "rounded-sm text-sm focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-blue-600",
    };

    internal static readonly TabsClasses Shadcn = new()
    {
        Root = "flex flex-col gap-2",
        List = "inline-flex h-9 w-fit items-center justify-center rounded-lg bg-muted p-[3px] text-muted-foreground",
        Tab = "inline-flex h-[calc(100%-1px)] flex-1 items-center justify-center gap-1.5 whitespace-nowrap rounded-md border border-transparent px-2 py-1 text-sm font-medium text-foreground transition-[color,box-shadow] focus-visible:outline-hidden focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 aria-disabled:pointer-events-none aria-disabled:opacity-50 data-[selected]:bg-background data-[selected]:shadow-sm dark:text-muted-foreground dark:data-[selected]:border-input dark:data-[selected]:bg-input/30 dark:data-[selected]:text-foreground",
        Panel = "flex-1 focus-visible:outline-hidden",
    };
}

public partial record EmblazorTheme
{
    public TabsClasses Tabs { get; init; } = new();
}
