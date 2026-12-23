namespace Emblazor;

/// <summary>
/// Slots of <see cref="EBreadcrumbs"/>. The last step has <c>aria-current="page"</c>. Separators are drawn by
/// CSS on <see cref="Item"/> (e.g. <c>li + li::before</c>), so assistive technology doesn't read them.
/// </summary>
public sealed record BreadcrumbsClasses
{
    public string? Root { get; init; }
    public string? List { get; init; }
    public string? Item { get; init; }

    /// <summary>A step with a link.</summary>
    public string? Link { get; init; }

    /// <summary>A step without a link.</summary>
    public string? Label { get; init; }

    internal static readonly BreadcrumbsClasses Default = new()
    {
        Root = "e-breadcrumbs",
        List = "e-breadcrumbs__list",
        Item = "e-breadcrumbs__item",
        Link = "e-breadcrumbs__link",
        Label = "e-breadcrumbs__text",
    };

    internal static readonly BreadcrumbsClasses Bootstrap = new()
    {
        Root = "e-bs-breadcrumbs",
        List = "breadcrumb mb-0",
        Item = "breadcrumb-item",
        Link = "link-underline-opacity-0 link-underline-opacity-100-hover",
        Label = "",
    };

    internal static readonly BreadcrumbsClasses Tailwind = new()
    {
        Root = "",
        List = "flex flex-wrap items-center gap-1.5 text-sm text-zinc-500 dark:text-zinc-400",
        Item = "inline-flex items-center gap-1.5 before:text-zinc-300 before:content-['/'] first:before:content-none dark:before:text-zinc-600",
        Link = "underline-offset-4 transition-colors hover:text-zinc-900 hover:underline aria-[current=page]:font-medium aria-[current=page]:text-zinc-900 dark:hover:text-zinc-100 dark:aria-[current=page]:text-zinc-100",
        Label = "aria-[current=page]:font-medium aria-[current=page]:text-zinc-900 dark:aria-[current=page]:text-zinc-100",
    };

    internal static readonly BreadcrumbsClasses Shadcn = new()
    {
        Root = "",
        List = "flex flex-wrap items-center gap-1.5 text-sm break-words text-muted-foreground sm:gap-2.5",
        Item = "inline-flex items-center gap-1.5 before:content-['/'] first:before:content-none sm:gap-2.5",
        Link = "transition-colors hover:text-foreground aria-[current=page]:font-normal aria-[current=page]:text-foreground",
        Label = "aria-[current=page]:font-normal aria-[current=page]:text-foreground",
    };
}

public partial record EmblazorTheme
{
    public BreadcrumbsClasses Breadcrumbs { get; init; } = new();
}
