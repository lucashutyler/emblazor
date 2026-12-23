namespace Emblazor;

public sealed record MenuClasses
{
    public string? Root { get; init; }

    /// <summary>Added to the trigger button's classes, which come from the theme's button look.</summary>
    public string? Trigger { get; init; }

    /// <summary>The chevron shown after a <c>Text</c> trigger.</summary>
    public string? Chevron { get; init; }

    /// <summary>Added to the button theme's spinner on the trigger.</summary>
    public string? Spinner { get; init; }

    /// <summary>The popover that holds the items.</summary>
    public string? Popup { get; init; }

    /// <summary>Every item. Destructive items have <c>data-variant="danger"</c>; disabled ones <c>aria-disabled="true"</c>.</summary>
    public string? Item { get; init; }

    public string? Heading { get; init; }

    public string? Divider { get; init; }

    internal static readonly MenuClasses Default = new()
    {
        Root = "e-menu",
        Trigger = "e-menu__trigger",
        Chevron = "e-menu__caret",
        Popup = "e-menu__content",
        Item = "e-menu__item",
        Heading = "e-menu__label",
        Divider = "e-menu__divider",
    };

    internal static readonly MenuClasses Bootstrap = new()
    {
        Root = "dropdown d-inline-block",
        Trigger = "",
        Chevron = "opacity-75",
        Popup = "dropdown-menu shadow",
        Item = "dropdown-item d-flex align-items-center gap-2",
        Heading = "dropdown-header",
        Divider = "dropdown-divider",
    };

    internal static readonly MenuClasses Tailwind = new()
    {
        Root = "relative inline-block",
        Trigger = "",
        Chevron = "size-4 opacity-60",
        Popup = "min-w-40 rounded-md border border-zinc-200 bg-white p-1 text-sm text-zinc-900 shadow-lg dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100",
        Item = "flex w-full cursor-pointer items-center gap-2 rounded px-2 py-1.5 text-start text-sm no-underline focus-visible:outline-hidden select-none hover:bg-zinc-100 focus:bg-zinc-100 aria-disabled:pointer-events-none aria-disabled:opacity-50 data-[variant=danger]:text-red-600 data-[variant=danger]:hover:bg-red-50 data-[variant=danger]:focus:bg-red-50 dark:hover:bg-zinc-800 dark:focus:bg-zinc-800 dark:data-[variant=danger]:text-red-400 dark:data-[variant=danger]:hover:bg-red-950 dark:data-[variant=danger]:focus:bg-red-950",
        Heading = "px-2 py-1.5 text-xs font-semibold text-zinc-500 dark:text-zinc-400",
        Divider = "-mx-1 my-1 h-px bg-zinc-200 dark:bg-zinc-800",
    };

    internal static readonly MenuClasses Shadcn = new()
    {
        Root = "relative inline-block",
        Trigger = "",
        Chevron = "size-4 opacity-50",
        Popup = "min-w-[8rem] overflow-x-hidden overflow-y-auto rounded-md border bg-popover p-1 text-popover-foreground shadow-md",
        Item = "relative flex w-full cursor-default items-center gap-2 rounded-sm px-2 py-1.5 text-start text-sm outline-hidden select-none hover:bg-accent hover:text-accent-foreground focus:bg-accent focus:text-accent-foreground aria-disabled:pointer-events-none aria-disabled:opacity-50 data-[variant=danger]:text-destructive data-[variant=danger]:hover:bg-destructive/10 data-[variant=danger]:hover:text-destructive data-[variant=danger]:focus:bg-destructive/10 data-[variant=danger]:focus:text-destructive dark:data-[variant=danger]:focus:bg-destructive/20",
        Heading = "px-2 py-1.5 text-sm font-medium",
        Divider = "-mx-1 my-1 h-px bg-border",
    };
}

public partial record EmblazorTheme
{
    public MenuClasses Menu { get; init; } = new();
}
