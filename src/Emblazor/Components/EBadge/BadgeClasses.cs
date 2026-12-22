namespace Emblazor;

public sealed record BadgeClasses
{
    /// <summary>The badge. It also has <c>data-variant</c>.</summary>
    public string? Root { get; init; }
    public string? Primary { get; init; }
    public string? Secondary { get; init; }
    public string? Outline { get; init; }
    public string? Success { get; init; }
    public string? Warning { get; init; }
    public string? Danger { get; init; }
    public string? Info { get; init; }

    /// <summary>The slot for one variant.</summary>
    public string? Variant(BadgeVariant variant) => variant switch
    {
        BadgeVariant.Secondary => Secondary,
        BadgeVariant.Outline => Outline,
        BadgeVariant.Success => Success,
        BadgeVariant.Warning => Warning,
        BadgeVariant.Danger => Danger,
        BadgeVariant.Info => Info,
        _ => Primary,
    };

    internal static readonly BadgeClasses Default = new()
    {
        Root = "e-badge",
        Primary = "e-badge--primary",
        Secondary = "e-badge--secondary",
        Outline = "e-badge--outline",
        Success = "e-badge--success",
        Warning = "e-badge--warning",
        Danger = "e-badge--danger",
        Info = "e-badge--info",
    };

    internal static readonly BadgeClasses Bootstrap = new()
    {
        Root = "badge",
        Primary = "text-bg-primary",
        Secondary = "text-bg-secondary",
        Outline = "border text-body",
        Success = "text-bg-success",
        Warning = "text-bg-warning",
        Danger = "text-bg-danger",
        Info = "text-bg-info",
    };

    internal static readonly BadgeClasses Tailwind = new()
    {
        Root = "inline-flex w-fit shrink-0 items-center gap-1 rounded-md border px-2 py-0.5 text-xs font-medium whitespace-nowrap",
        Primary = "border-transparent bg-blue-600 text-white dark:bg-blue-500",
        Secondary = "border-transparent bg-zinc-100 text-zinc-900 dark:bg-zinc-800 dark:text-zinc-100",
        Outline = "border-zinc-300 text-zinc-700 dark:border-zinc-700 dark:text-zinc-300",
        Success = "border-transparent bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300",
        Warning = "border-transparent bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300",
        Danger = "border-transparent bg-red-100 text-red-800 dark:bg-red-950 dark:text-red-300",
        Info = "border-transparent bg-sky-100 text-sky-800 dark:bg-sky-950 dark:text-sky-300",
    };

    internal static readonly BadgeClasses Shadcn = new()
    {
        Root = "inline-flex w-fit shrink-0 items-center justify-center gap-1 overflow-hidden rounded-md border px-2 py-0.5 text-xs font-medium whitespace-nowrap [&>svg]:pointer-events-none [&>svg]:size-3",
        Primary = "border-transparent bg-primary text-primary-foreground",
        Secondary = "border-transparent bg-secondary text-secondary-foreground",
        Outline = "text-foreground",
        Success = "border-transparent bg-emerald-500/15 text-emerald-700 dark:text-emerald-400",
        Warning = "border-transparent bg-amber-500/15 text-amber-700 dark:text-amber-400",
        Danger = "border-transparent bg-destructive text-white dark:bg-destructive/60",
        Info = "border-transparent bg-sky-500/15 text-sky-700 dark:text-sky-400",
    };
}

public partial record EmblazorTheme
{
    public BadgeClasses Badge { get; init; } = new();
}
