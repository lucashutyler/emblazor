namespace Emblazor;

public sealed record ButtonClasses
{
    public string? Root { get; init; }
    public string? Primary { get; init; }
    public string? Secondary { get; init; }
    public string? Outline { get; init; }
    public string? Danger { get; init; }
    public string? Ghost { get; init; }
    public string? Link { get; init; }
    public string? Small { get; init; }
    public string? Medium { get; init; }
    public string? Large { get; init; }
    public string? Spinner { get; init; }

    /// <summary>The slot for one variant.</summary>
    public string? Variant(ButtonVariant variant) => variant switch
    {
        ButtonVariant.Primary => Primary,
        ButtonVariant.Secondary => Secondary,
        ButtonVariant.Outline => Outline,
        ButtonVariant.Danger => Danger,
        ButtonVariant.Ghost => Ghost,
        ButtonVariant.Link => Link,
        _ => null,
    };

    /// <summary>The slot for one size.</summary>
    public string? Size(ButtonSize size) => size switch
    {
        ButtonSize.Small => Small,
        ButtonSize.Large => Large,
        _ => Medium,
    };

    internal static readonly ButtonClasses Default = new()
    {
        Root = "e-btn",
        Primary = "e-btn--primary",
        Secondary = "e-btn--secondary",
        Outline = "e-btn--outline",
        Danger = "e-btn--danger",
        Ghost = "e-btn--ghost",
        Link = "e-btn--link",
        Small = "e-btn--sm",
        Medium = "e-btn--md",
        Large = "e-btn--lg",
        Spinner = "e-spinner e-spinner--sm",
    };

    internal static readonly ButtonClasses Bootstrap = new()
    {
        Root = "btn d-inline-flex align-items-center justify-content-center gap-2",
        Primary = "btn-primary",
        Secondary = "btn-secondary",
        Outline = "btn-outline-secondary e-bs-btn-outline",
        Danger = "btn-danger",
        Ghost = "btn-link e-bs-btn-ghost text-decoration-none",
        Link = "btn-link",
        Small = "btn-sm",
        Medium = "",
        Large = "btn-lg",
        Spinner = "spinner-border spinner-border-sm",
    };

    internal static readonly ButtonClasses Tailwind = new()
    {
        Root = "inline-flex items-center justify-center gap-2 rounded-md font-medium whitespace-nowrap transition-colors cursor-pointer focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600 disabled:pointer-events-none disabled:opacity-50 data-[pending]:cursor-wait data-[pending]:opacity-80",
        Primary = "bg-blue-600 text-white shadow-sm hover:bg-blue-700 dark:bg-blue-600 dark:hover:bg-blue-700",
        Secondary = "bg-zinc-100 text-zinc-900 hover:bg-zinc-200 dark:bg-zinc-800 dark:text-zinc-100 dark:hover:bg-zinc-700",
        Outline = "border border-zinc-300 bg-white text-zinc-900 shadow-sm hover:bg-zinc-50 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100 dark:hover:bg-zinc-800",
        Danger = "bg-red-600 text-white shadow-sm hover:bg-red-700 dark:bg-red-600 dark:hover:bg-red-700",
        Ghost = "text-zinc-700 hover:bg-zinc-100 dark:text-zinc-300 dark:hover:bg-zinc-800",
        Link = "text-blue-600 underline-offset-4 hover:underline dark:text-blue-400",
        Small = "h-8 px-3 text-xs",
        Medium = "h-9 px-4 text-sm",
        Large = "h-11 px-6 text-base",
        Spinner = "size-4 animate-spin motion-reduce:animate-[spin_1.6s_linear_infinite] rounded-full border-2 border-current border-e-transparent",
    };

    internal static readonly ButtonClasses Shadcn = new()
    {
        Root = "inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-md text-sm font-medium transition-all cursor-pointer focus-visible:outline-hidden focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] disabled:pointer-events-none disabled:opacity-50 data-[pending]:cursor-wait data-[pending]:opacity-80",
        Primary = "bg-primary text-primary-foreground shadow-xs hover:bg-primary/90",
        Secondary = "bg-secondary text-secondary-foreground shadow-xs hover:bg-secondary/80",
        Outline = "border bg-background shadow-xs hover:bg-accent hover:text-accent-foreground dark:bg-input/30 dark:border-input dark:hover:bg-input/50",
        Danger = "bg-destructive text-white shadow-xs hover:bg-destructive/90 focus-visible:ring-destructive/20 dark:focus-visible:ring-destructive/40 dark:bg-destructive/60",
        Ghost = "hover:bg-accent hover:text-accent-foreground dark:hover:bg-accent/50",
        Link = "text-primary underline-offset-4 hover:underline",
        Small = "h-8 gap-1.5 px-3",
        Medium = "h-9 px-4 py-2",
        Large = "h-10 px-6",
        Spinner = "size-4 animate-spin motion-reduce:animate-[spin_1.6s_linear_infinite] rounded-full border-2 border-current border-e-transparent",
    };
}

public partial record EmblazorTheme
{
    public ButtonClasses Button { get; init; } = new();
}
