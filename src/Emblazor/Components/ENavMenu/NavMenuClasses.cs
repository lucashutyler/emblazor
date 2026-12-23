namespace Emblazor;

/// <summary>
/// Slots of <see cref="ENavMenu"/>, <see cref="ENavLink"/> and <see cref="ENavGroup"/>. The current page's link has
/// <c>aria-current="page"</c>; a group containing it has <c>data-active</c> and is <c>[open]</c>.
/// </summary>
public sealed record NavMenuClasses
{
    public string? Root { get; init; }
    public string? List { get; init; }
    public string? Item { get; init; }
    public string? Link { get; init; }
    public string? Icon { get; init; }

    /// <summary>The text of a link or a group's title.</summary>
    public string? Label { get; init; }

    public string? Badge { get; init; }

    /// <summary>A group's <c>&lt;details&gt;</c> element.</summary>
    public string? Group { get; init; }

    /// <summary>A group's <c>&lt;summary&gt;</c>, which toggles it.</summary>
    public string? GroupTrigger { get; init; }

    /// <summary>The chevron in a group's summary. It points down.</summary>
    public string? GroupChevron { get; init; }

    /// <summary>The list of a group's items.</summary>
    public string? GroupList { get; init; }

    internal static readonly NavMenuClasses Default = new()
    {
        Root = "e-nav",
        List = "e-nav__list",
        Item = "e-nav__item",
        Link = "e-nav__link",
        Icon = "e-nav__icon",
        Label = "e-nav__text",
        Badge = "e-nav__badge",
        Group = "e-nav__group",
        GroupTrigger = "e-nav__link e-nav__summary",
        GroupChevron = "e-nav__chevron",
        GroupList = "e-nav__list e-nav__sublist",
    };

    internal static readonly NavMenuClasses Bootstrap = new()
    {
        Root = "e-bs-nav",
        List = "nav nav-pills flex-column gap-1",
        Item = "nav-item",
        Link = "nav-link d-flex align-items-center gap-2",
        Icon = "e-bs-nav__icon",
        Label = "flex-grow-1 text-truncate",
        Badge = "badge rounded-pill text-bg-secondary",
        Group = "",
        GroupTrigger = "nav-link d-flex align-items-center gap-2",
        GroupChevron = "e-bs-nav__chevron flex-shrink-0",
        GroupList = "nav nav-pills flex-column gap-1 mt-1 ms-3 ps-2 border-start",
    };

    internal static readonly NavMenuClasses Tailwind = new()
    {
        Root = "text-sm",
        List = "grid gap-0.5",
        Item = "",
        Link = "flex items-center gap-2.5 rounded-md px-2.5 py-1.5 font-medium text-zinc-600 transition-colors hover:bg-zinc-100 hover:text-zinc-900 focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-blue-600 aria-disabled:opacity-50 aria-disabled:cursor-default aria-[current=page]:bg-blue-50 aria-[current=page]:text-blue-700 dark:text-zinc-400 dark:hover:bg-zinc-800/70 dark:hover:text-zinc-100 dark:aria-[current=page]:bg-blue-500/15 dark:aria-[current=page]:text-blue-300",
        Icon = "inline-flex size-4 shrink-0 items-center justify-center [&>svg]:size-4",
        Label = "min-w-0 flex-1 truncate",
        Badge = "ms-auto inline-flex h-5 min-w-5 items-center justify-center rounded-full bg-zinc-100 px-1.5 text-xs font-medium tabular-nums text-zinc-600 dark:bg-zinc-800 dark:text-zinc-300",
        Group = "",
        GroupTrigger = "flex cursor-pointer select-none items-center gap-2.5 rounded-md px-2.5 py-1.5 font-medium text-zinc-600 transition-colors hover:bg-zinc-100 hover:text-zinc-900 focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-blue-600 dark:text-zinc-400 dark:hover:bg-zinc-800/70 dark:hover:text-zinc-100 [[data-active]>&]:text-zinc-900 dark:[[data-active]>&]:text-zinc-100",
        GroupChevron = "ms-auto size-4 shrink-0 -rotate-90 rtl:rotate-90 text-zinc-400 transition-transform duration-200 [[open]>summary>&]:rotate-0",
        GroupList = "mt-0.5 ms-[1.125rem] grid gap-0.5 border-s border-zinc-200 ps-2.5 dark:border-zinc-800",
    };

    internal static readonly NavMenuClasses Shadcn = new()
    {
        Root = "text-sm",
        List = "flex w-full min-w-0 flex-col gap-1",
        Item = "relative",
        Link = "flex h-8 w-full items-center gap-2 overflow-hidden rounded-md p-2 text-start focus-visible:outline-hidden transition-[color,background-color] hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 aria-disabled:opacity-50 aria-disabled:cursor-default aria-[current=page]:bg-accent aria-[current=page]:font-medium aria-[current=page]:text-accent-foreground",
        Icon = "inline-flex size-4 shrink-0 items-center justify-center [&>svg]:size-4",
        Label = "min-w-0 flex-1 truncate",
        Badge = "ms-auto flex h-5 min-w-5 items-center justify-center rounded-md px-1 text-xs font-medium tabular-nums text-muted-foreground",
        Group = "",
        GroupTrigger = "flex h-8 w-full cursor-pointer select-none items-center gap-2 rounded-md p-2 focus-visible:outline-hidden transition-[color,background-color] hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 [[data-active]>&]:font-medium",
        GroupChevron = "ms-auto size-4 shrink-0 -rotate-90 rtl:rotate-90 text-muted-foreground transition-transform duration-200 [[open]>summary>&]:rotate-0",
        GroupList = "mx-3.5 mt-1 flex min-w-0 flex-col gap-1 border-s px-2.5 py-0.5",
    };
}

public partial record EmblazorTheme
{
    public NavMenuClasses NavMenu { get; init; } = new();
}
