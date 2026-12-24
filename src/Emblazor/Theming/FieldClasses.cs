namespace Emblazor;

/// <summary>
/// The parts every field shares. A theme sets them once, in <see cref="EmblazorTheme.Field"/>; a field's own record
/// overrides one only where that field differs.
/// </summary>
public sealed record FieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }
    public string? Input { get; init; }
    public string? Textarea { get; init; }
    public string? Select { get; init; }
    public string? Group { get; init; }
    public string? Adornment { get; init; }

    internal static readonly FieldClasses Default = new()
    {
        Root = "e-field",
        Label = "e-field__label",
        RequiredMark = "e-field__required",
        Hint = "e-field__hint",
        Error = "e-field__error",
        Input = "e-input",
        Textarea = "e-input e-textarea",
        Select = "e-input e-select",
        Group = "e-input-group",
        Adornment = "e-input-group__addon",
    };

    internal static readonly FieldClasses Bootstrap = new()
    {
        Root = "mb-3",
        Label = "form-label",
        RequiredMark = "text-danger ms-1",
        Hint = "form-text",
        Error = "invalid-feedback",
        Input = "form-control",
        Textarea = "form-control",
        Select = "form-select",
        Group = "input-group",
        Adornment = "input-group-text",
    };

    internal static readonly FieldClasses Tailwind = new()
    {
        Root = "grid content-start gap-1.5",
        Label = "text-sm font-medium text-zinc-900 dark:text-zinc-100",
        RequiredMark = "ms-0.5 text-red-600 dark:text-red-400",
        Hint = "text-sm text-zinc-500 dark:text-zinc-400",
        Error = "text-sm font-medium text-red-600 dark:text-red-400",
        Input = "block h-9 w-full min-w-0 rounded-md border border-zinc-300 bg-white px-3 text-sm text-zinc-900 shadow-sm placeholder:text-zinc-400 focus:border-blue-500 focus:outline-hidden focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 aria-invalid:focus:ring-red-500/30 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100",
        Textarea = "block min-h-20 w-full rounded-md border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900 shadow-sm placeholder:text-zinc-400 focus:border-blue-500 focus:outline-hidden focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100",
        Select = "block h-9 w-full rounded-md border border-zinc-300 bg-white px-3 pe-8 text-sm text-zinc-900 shadow-sm focus:border-blue-500 focus:outline-hidden focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100",
        Group = "flex items-stretch [&>*:not(:first-child)]:-ms-px [&>*:not(:first-child)]:rounded-s-none [&>*:not(:last-child)]:rounded-e-none",
        Adornment = "inline-flex items-center rounded-md border border-zinc-300 bg-zinc-50 px-3 text-sm text-zinc-500 dark:border-zinc-700 dark:bg-zinc-800 dark:text-zinc-400",
    };

    internal static readonly FieldClasses Shadcn = new()
    {
        Root = "grid content-start gap-2",
        Label = "flex items-center gap-1 text-sm leading-none font-medium select-none",
        RequiredMark = "text-destructive",
        Hint = "text-muted-foreground text-sm",
        Error = "text-destructive text-sm",
        Input = "flex h-9 w-full min-w-0 rounded-md border border-input bg-transparent px-3 py-1 text-base shadow-xs transition-[color,box-shadow] focus-visible:outline-hidden placeholder:text-muted-foreground selection:bg-primary selection:text-primary-foreground disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 md:text-sm dark:bg-input/30 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive",
        Textarea = "flex field-sizing-content min-h-16 w-full rounded-md border border-input bg-transparent px-3 py-2 text-base shadow-xs transition-[color,box-shadow] focus-visible:outline-hidden placeholder:text-muted-foreground disabled:cursor-not-allowed disabled:opacity-50 md:text-sm dark:bg-input/30 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive",
        Select = "flex h-9 w-full items-center justify-between gap-2 rounded-md border border-input bg-transparent px-3 py-2 text-sm whitespace-nowrap shadow-xs transition-[color,box-shadow] focus-visible:outline-hidden disabled:cursor-not-allowed disabled:opacity-50 dark:bg-input/30 dark:hover:bg-input/50 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive",
        Group = "flex items-stretch [&>*:not(:first-child)]:-ms-px [&>*:not(:first-child)]:rounded-s-none [&>*:not(:last-child)]:rounded-e-none",
        Adornment = "inline-flex items-center rounded-md border border-input bg-muted px-3 text-sm text-muted-foreground",
    };
}

public partial record EmblazorTheme
{
    public FieldClasses Field { get; init; } = new();
}
