namespace KindlingUI;

public sealed record ProgressClasses
{
    /// <summary>The wrapper. It has <c>data-state="determinate"</c> or <c>data-state="indeterminate"</c>.</summary>
    public string? Root { get; init; }

    /// <summary>The row above the bar with the label and the percentage.</summary>
    public string? Header { get; init; }
    public string? Label { get; init; }
    public string? Value { get; init; }

    /// <summary>The native <c>&lt;progress&gt;</c> element. Style its bar with <c>::-webkit-progress-value</c> and <c>::-moz-progress-bar</c>.</summary>
    public string? Bar { get; init; }

    internal static readonly ProgressClasses Default = new()
    {
        Root = "k-progress",
        Header = "k-progress__header",
        Label = "k-progress__label",
        Value = "k-progress__value",
        Bar = "k-progress__bar",
    };

    internal static readonly ProgressClasses Bootstrap = new()
    {
        Root = "",
        Header = "d-flex justify-content-between align-items-baseline gap-2 mb-1 small",
        Label = "fw-medium",
        Value = "text-body-secondary",
        Bar = "progress w-100 p-0 border-0",
    };

    internal static readonly ProgressClasses Tailwind = new()
    {
        Root = "grid gap-1.5",
        Header = "flex items-baseline justify-between gap-2 text-sm",
        Label = "font-medium text-zinc-900 dark:text-zinc-100",
        Value = "tabular-nums text-zinc-500 dark:text-zinc-400",
        Bar = "block h-2 w-full appearance-none overflow-hidden rounded-full border-0 bg-zinc-200 dark:bg-zinc-800 [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:rounded-full [&::-webkit-progress-value]:bg-blue-600 [&::-webkit-progress-value]:transition-all dark:[&::-webkit-progress-value]:bg-blue-500 [&::-moz-progress-bar]:rounded-full [&::-moz-progress-bar]:bg-blue-600 dark:[&::-moz-progress-bar]:bg-blue-500 indeterminate:animate-pulse indeterminate:bg-blue-600/50",
    };

    internal static readonly ProgressClasses Shadcn = new()
    {
        Root = "grid gap-2",
        Header = "flex items-baseline justify-between gap-2 text-sm",
        Label = "leading-none font-medium",
        Value = "text-muted-foreground tabular-nums",
        Bar = "block h-2 w-full appearance-none overflow-hidden rounded-full border-0 bg-primary/20 [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:bg-primary [&::-webkit-progress-value]:transition-all [&::-moz-progress-bar]:bg-primary indeterminate:animate-pulse indeterminate:bg-primary/60",
    };
}

public partial record KindlingTheme
{
    public ProgressClasses Progress { get; init; } = new();
}
