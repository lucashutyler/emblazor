namespace Emblazor;

public sealed record AlertClasses
{
    /// <summary>The alert. It also has <c>data-level</c> (<c>info</c>, <c>success</c>, <c>warning</c> or <c>error</c>).</summary>
    public string? Root { get; init; }
    public string? Info { get; init; }
    public string? Success { get; init; }
    public string? Warning { get; init; }
    public string? Error { get; init; }
    public string? Icon { get; init; }
    public string? Content { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Close { get; init; }

    /// <summary>The slot for one level.</summary>
    public string? Level(EMessageLevel level) => level switch
    {
        EMessageLevel.Success => Success,
        EMessageLevel.Warning => Warning,
        EMessageLevel.Error => Error,
        _ => Info,
    };

    internal static readonly AlertClasses Default = new()
    {
        Root = "e-alert",
        Info = "e-alert--info",
        Success = "e-alert--success",
        Warning = "e-alert--warning",
        Error = "e-alert--error",
        Icon = "e-alert__icon",
        Content = "e-alert__content",
        Title = "e-alert__title",
        Description = "e-alert__description",
        Close = "e-alert__dismiss",
    };

    internal static readonly AlertClasses Bootstrap = new()
    {
        Root = "alert d-flex align-items-start gap-2",
        Info = "alert-info",
        Success = "alert-success",
        Warning = "alert-warning",
        Error = "alert-danger",
        Icon = "flex-shrink-0 lh-1 mt-1",
        Content = "flex-grow-1",
        Title = "alert-heading fw-semibold mb-1",
        Description = "",
        Close = "btn-close flex-shrink-0",
    };

    internal static readonly AlertClasses Tailwind = new()
    {
        Root = "flex w-full items-start gap-3 rounded-lg border px-4 py-3 text-sm",
        Info = "border-sky-200 bg-sky-50 text-sky-900 dark:border-sky-900 dark:bg-sky-950 dark:text-sky-100",
        Success = "border-emerald-200 bg-emerald-50 text-emerald-900 dark:border-emerald-900 dark:bg-emerald-950 dark:text-emerald-100",
        Warning = "border-amber-200 bg-amber-50 text-amber-900 dark:border-amber-900 dark:bg-amber-950 dark:text-amber-100",
        Error = "border-red-200 bg-red-50 text-red-900 dark:border-red-900 dark:bg-red-950 dark:text-red-100",
        Icon = "mt-0.5 size-4 shrink-0 [&>svg]:size-4",
        Content = "grid flex-1 gap-1",
        Title = "font-medium leading-5 tracking-tight",
        Description = "opacity-90 [&_p]:leading-relaxed [&_a]:font-medium [&_a]:underline [&_a]:underline-offset-4",
        Close = "-m-1 inline-flex size-6 shrink-0 cursor-pointer items-center justify-center rounded-md opacity-60 hover:opacity-100",
    };

    internal static readonly AlertClasses Shadcn = new()
    {
        Root = "relative flex w-full items-start gap-3 rounded-lg border bg-card px-4 py-3 text-sm text-card-foreground",
        Info = "",
        Success = "",
        Warning = "",
        Error = "group/alert text-destructive",
        Icon = "mt-0.5 size-4 shrink-0 [&>svg]:size-4",
        Content = "grid flex-1 gap-0.5",
        Title = "min-h-4 font-medium tracking-tight",
        Description = "text-sm text-muted-foreground [&_p]:leading-relaxed [&_p+p]:mt-1 [&_a]:font-medium [&_a]:text-foreground [&_a]:underline [&_a]:underline-offset-4 group-data-[level=error]/alert:text-destructive/90",
        Close = "-m-1 inline-flex size-6 shrink-0 cursor-pointer items-center justify-center rounded-md opacity-70 transition-opacity focus-visible:outline-hidden hover:opacity-100 focus-visible:ring-[3px] focus-visible:ring-ring/50",
    };
}

public partial record EmblazorTheme
{
    public AlertClasses Alert { get; init; } = new();
}
