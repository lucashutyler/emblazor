namespace KindlingUI;

public sealed record TreeViewClasses
{
    /// <summary>The <c>role="tree"</c> list.</summary>
    public string? Root { get; init; }

    /// <summary>A nested <c>role="group"</c> list of child nodes.</summary>
    public string? Group { get; init; }

    /// <summary>A <c>role="treeitem"</c>. It takes focus, but the visible focus ring belongs on <see cref="Row"/>.</summary>
    public string? Item { get; init; }

    /// <summary>The <c>details</c> element of a node with children.</summary>
    public string? Branch { get; init; }

    /// <summary>
    /// A node's visible line (the <c>summary</c> of a branch). Has <c>data-selected</c> when selected and
    /// <c>data-focus-visible</c> while its node has keyboard focus.
    /// </summary>
    public string? Row { get; init; }

    /// <summary>The expand indicator. Rotate it under an open branch, e.g. <c>[open] &gt; summary &gt; &amp;</c>.</summary>
    public string? Toggle { get; init; }

    public string? Label { get; init; }

    public string? Checkbox { get; init; }

    /// <summary>Stands in for the children of a node that hasn't loaded them yet.</summary>
    public string? Placeholder { get; init; }

    public string? LoadLink { get; init; }

    /// <summary>The Save selection button shown without JavaScript.</summary>
    public string? SaveButton { get; init; }

    internal static readonly TreeViewClasses Default = new()
    {
        Root = "k-tree",
        Group = "k-tree__group",
        Item = "k-tree__item",
        Branch = "k-tree__branch",
        Row = "k-tree__row",
        Toggle = "k-tree__toggle",
        Label = "k-tree__label",
        Checkbox = "k-checkbox",
        Placeholder = "k-tree__placeholder",
        LoadLink = "k-tree__load",
        SaveButton = "k-btn k-btn--outline k-btn--sm",
    };

    internal static readonly TreeViewClasses Bootstrap = new()
    {
        Root = "k-bs-tree list-unstyled mb-0",
        Group = "list-unstyled mb-0 ps-3",
        Item = "",
        Branch = "",
        Row = "d-flex align-items-center gap-2 rounded px-2 py-1",
        Toggle = "k-bs-tree__toggle text-body-secondary small",
        Label = "d-inline-flex align-items-center gap-2 flex-grow-1 mb-0",
        Checkbox = "form-check-input mt-0",
        Placeholder = "px-2 py-1 small text-body-secondary",
        LoadLink = "link-secondary",
        SaveButton = "btn btn-outline-secondary btn-sm mt-2",
    };

    internal static readonly TreeViewClasses Tailwind = new()
    {
        Root = "text-sm text-zinc-900 dark:text-zinc-100",
        Group = "pl-4",
        Item = "outline-none",
        Branch = "",
        Row = "flex cursor-pointer select-none items-center gap-1.5 rounded-md px-2 py-1 outline-none hover:bg-zinc-100 focus-visible:outline-2 focus-visible:outline-blue-600 data-[focus-visible]:outline-2 data-[focus-visible]:-outline-offset-2 data-[focus-visible]:outline-blue-600 data-[selected]:bg-blue-50 data-[selected]:text-blue-900 dark:hover:bg-zinc-800 dark:data-[selected]:bg-blue-950/50 dark:data-[selected]:text-blue-100",
        Toggle = "inline-flex size-4 shrink-0 items-center justify-center text-xs text-zinc-500 transition-transform [[open]>summary>&]:rotate-90 dark:text-zinc-400",
        Label = "flex min-w-0 flex-1 items-center gap-2",
        Checkbox = "size-4 rounded border-zinc-300 accent-blue-600",
        Placeholder = "px-2 py-1 text-zinc-500 dark:text-zinc-400",
        LoadLink = "text-blue-600 underline-offset-4 hover:underline dark:text-blue-400",
        SaveButton = "mt-2 inline-flex h-8 items-center rounded-md border border-zinc-300 bg-white px-3 text-sm font-medium shadow-sm hover:bg-zinc-50 dark:border-zinc-700 dark:bg-zinc-900 dark:hover:bg-zinc-800",
    };

    internal static readonly TreeViewClasses Shadcn = new()
    {
        Root = "text-sm",
        Group = "ml-3.5 border-l pl-2",
        Item = "outline-none",
        Branch = "",
        Row = "flex cursor-pointer select-none items-center gap-2 rounded-md px-2 py-1.5 outline-none transition-colors hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 data-[focus-visible]:ring-[3px] data-[focus-visible]:ring-ring/50 data-[selected]:bg-accent data-[selected]:font-medium data-[selected]:text-accent-foreground",
        Toggle = "inline-flex size-4 shrink-0 items-center justify-center text-xs text-muted-foreground transition-transform [[open]>summary>&]:rotate-90",
        Label = "flex min-w-0 flex-1 items-center gap-2",
        Checkbox = "size-4 shrink-0 rounded-[4px] border border-input accent-primary",
        Placeholder = "px-2 py-1.5 text-muted-foreground",
        LoadLink = "text-primary underline-offset-4 hover:underline",
        SaveButton = "mt-2 inline-flex h-8 items-center justify-center rounded-md border bg-background px-3 text-sm font-medium shadow-xs hover:bg-accent hover:text-accent-foreground",
    };
}

public partial record KindlingTheme
{
    public TreeViewClasses TreeView { get; init; } = new();
}
