namespace KindlingUI;

public sealed record PaginationClasses
{
    public string? Root { get; init; }
    public string? List { get; init; }
    public string? Item { get; init; }

    /// <summary>Page links. The current page has <c>aria-current="page"</c>; unavailable ones have <c>aria-disabled="true"</c>.</summary>
    public string? Link { get; init; }

    public string? Ellipsis { get; init; }

    internal static readonly PaginationClasses Default = new()
    {
        Root = "k-pagination",
        List = "k-pagination__list",
        Item = "k-pagination__item",
        Link = "k-pagination__link",
        Ellipsis = "k-pagination__ellipsis",
    };

    internal static readonly PaginationClasses Bootstrap = new()
    {
        Root = "k-bs-pagination",
        List = "pagination pagination-sm mb-0 flex-wrap",
        Item = "page-item",
        Link = "page-link",
        Ellipsis = "page-link border-0 bg-transparent",
    };

    internal static readonly PaginationClasses Tailwind = new()
    {
        Root = "",
        Item = "",
        List = "flex flex-wrap items-center gap-1",
        Link = "inline-flex h-8 min-w-8 items-center justify-center rounded-md px-2.5 text-sm font-medium text-zinc-700 hover:bg-zinc-100 aria-[current=page]:bg-zinc-900 aria-[current=page]:text-white aria-disabled:pointer-events-none aria-disabled:opacity-40 dark:text-zinc-300 dark:hover:bg-zinc-800 dark:aria-[current=page]:bg-white dark:aria-[current=page]:text-zinc-900",
        Ellipsis = "inline-flex h-8 min-w-8 items-center justify-center text-zinc-500",
    };

    internal static readonly PaginationClasses Shadcn = new()
    {
        Root = "mx-auto flex w-full justify-center sm:mx-0 sm:w-auto",
        List = "flex flex-row flex-wrap items-center gap-1",
        Item = "",
        Link = "inline-flex h-9 min-w-9 items-center justify-center gap-1 rounded-md px-3 text-sm font-medium whitespace-nowrap transition-all hover:bg-accent hover:text-accent-foreground aria-[current=page]:border aria-[current=page]:bg-background aria-[current=page]:shadow-xs aria-disabled:pointer-events-none aria-disabled:opacity-50 dark:aria-[current=page]:border-input dark:aria-[current=page]:bg-input/30",
        Ellipsis = "flex size-9 items-center justify-center text-muted-foreground",
    };
}

public partial record KindlingTheme
{
    public PaginationClasses Pagination { get; init; } = new();
}
