using KindlingUI.Theming;

namespace KindlingUI;

public sealed record CheckboxClasses
{
    public string? Root { get; init; }

    /// <summary>The element around the checkbox and its label.</summary>
    public string? Control { get; init; }
    public string? Input { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly CheckboxClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Control = "k-choice",
        Input = "k-checkbox",
        Label = "k-choice__label",
        RequiredMark = FieldLook.Default.RequiredMark,
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly CheckboxClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Control = "form-check",
        Input = "form-check-input",
        Label = "form-check-label",
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly CheckboxClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Control = "flex items-center gap-2",
        Input = "size-4 shrink-0 cursor-pointer rounded accent-blue-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:outline-2 aria-invalid:outline-red-500",
        Label = "text-sm font-medium text-zinc-900 select-none dark:text-zinc-100",
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly CheckboxClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Control = "flex items-center gap-3",
        Input = "peer size-4 shrink-0 cursor-pointer rounded-[4px] accent-primary outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40",
        Label = "text-sm leading-none font-medium select-none peer-disabled:cursor-not-allowed peer-disabled:opacity-50",
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public CheckboxClasses Checkbox { get; init; } = new();
}
