namespace KindlingUI;

public sealed record ToastClasses
{
    public string? Region { get; init; }
    public string? Root { get; init; }
    public string? Info { get; init; }
    public string? Success { get; init; }
    public string? Warning { get; init; }
    public string? Error { get; init; }
    public string? Content { get; init; }
    public string? Title { get; init; }
    public string? Message { get; init; }
    public string? Close { get; init; }

    internal string? Level(ToastLevel level) => level switch
    {
        ToastLevel.Success => Success,
        ToastLevel.Warning => Warning,
        ToastLevel.Error => Error,
        _ => Info,
    };

    internal static readonly ToastClasses Default = new()
    {
        Region = "k-toasts",
        Root = "k-toast",
        Info = "k-toast--info",
        Success = "k-toast--success",
        Warning = "k-toast--warning",
        Error = "k-toast--error",
        Content = "k-toast__content",
        Title = "k-toast__title",
        Message = "k-toast__message",
        Close = "k-toast__close",
    };

    internal static readonly ToastClasses Bootstrap = new()
    {
        Region = "toast-container p-3",
        Root = "toast show align-items-center border-0",
        Info = "text-bg-primary",
        Success = "text-bg-success",
        Warning = "text-bg-warning",
        Error = "text-bg-danger",
        Content = "d-flex",
        Title = "fw-semibold d-block",
        Message = "toast-body",
        Close = "btn-close btn-close-white me-2 m-auto",
    };

    internal static readonly ToastClasses Tailwind = new()
    {
        Region = "flex flex-col gap-2 p-4",
        Root = "pointer-events-auto w-80 overflow-hidden rounded-lg border shadow-lg",
        Info = "border-zinc-200 bg-white text-zinc-900 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100",
        Success = "border-emerald-200 bg-emerald-50 text-emerald-900 dark:border-emerald-800 dark:bg-emerald-950 dark:text-emerald-100",
        Warning = "border-amber-200 bg-amber-50 text-amber-900 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-100",
        Error = "border-red-200 bg-red-50 text-red-900 dark:border-red-800 dark:bg-red-950 dark:text-red-100",
        Content = "flex items-start gap-3 p-4",
        Title = "block text-sm font-semibold",
        Message = "flex-1 text-sm",
        Close = "inline-flex size-6 shrink-0 items-center justify-center rounded-md opacity-60 hover:opacity-100 cursor-pointer",
    };

    internal static readonly ToastClasses Shadcn = new()
    {
        Region = "flex flex-col gap-2 p-4",
        Root = "pointer-events-auto w-[356px] overflow-hidden rounded-md border bg-background text-foreground shadow-lg",
        Info = "",
        Success = "",
        Warning = "",
        Error = "border-destructive/50 text-destructive dark:border-destructive",
        Content = "flex items-start gap-3 p-4",
        Title = "block text-sm font-semibold",
        Message = "flex-1 text-sm",
        Close = "inline-flex size-6 shrink-0 items-center justify-center rounded-md text-foreground/50 hover:text-foreground cursor-pointer",
    };
}

public partial record KindlingTheme
{
    public ToastClasses Toast { get; init; } = new();
}
