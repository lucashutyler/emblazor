namespace KindlingUI;

public sealed record FormClasses
{
    public string? Root { get; init; }
    public string? Errors { get; init; }
    public string? ErrorList { get; init; }

    internal static readonly FormClasses Default = new()
    {
        Root = "k-form",
        Errors = "k-form__errors",
        ErrorList = "k-form__error-list",
    };

    internal static readonly FormClasses Bootstrap = new()
    {
        Root = "",
        Errors = "alert alert-danger",
        ErrorList = "mb-0 ps-3",
    };

    internal static readonly FormClasses Tailwind = new()
    {
        Root = "grid gap-4",
        Errors = "rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800 dark:border-red-900 dark:bg-red-950 dark:text-red-200",
        ErrorList = "list-disc space-y-1 pl-5",
    };

    internal static readonly FormClasses Shadcn = new()
    {
        Root = "grid gap-6",
        Errors = "relative w-full rounded-lg border border-destructive/50 px-4 py-3 text-sm text-destructive bg-card",
        ErrorList = "list-disc space-y-1 pl-5",
    };
}

public partial record KindlingTheme
{
    public FormClasses Form { get; init; } = new();
}
