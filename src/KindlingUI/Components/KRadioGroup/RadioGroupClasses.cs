using KindlingUI.Theming;

namespace KindlingUI;

public sealed record RadioGroupClasses
{
    /// <summary>The <c>fieldset</c>.</summary>
    public string? Root { get; init; }
    public string? Legend { get; init; }
    public string? RequiredMark { get; init; }

    /// <summary>The element around the options. It carries <c>data-orientation</c>.</summary>
    public string? Options { get; init; }

    /// <summary>Added to <see cref="Options"/> when the orientation is horizontal.</summary>
    public string? Horizontal { get; init; }

    /// <summary>The element around one radio and its label.</summary>
    public string? Option { get; init; }
    public string? Input { get; init; }
    public string? OptionLabel { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly RadioGroupClasses Default = new()
    {
        Root = "k-field k-radio-group",
        Legend = "k-field__label k-radio-group__legend",
        RequiredMark = FieldLook.Default.RequiredMark,
        Options = "k-radio-group__options",
        Horizontal = "k-radio-group__options--horizontal",
        Option = "k-choice",
        Input = "k-radio",
        OptionLabel = "k-choice__text",
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly RadioGroupClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Legend = "form-label fs-6",
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Options = "",
        Horizontal = "d-flex flex-wrap column-gap-4",
        Option = "form-check",
        Input = "form-check-input",
        OptionLabel = "form-check-label",
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly RadioGroupClasses Tailwind = new()
    {
        Root = "m-0 grid min-w-0 gap-1.5 border-0 p-0",
        Legend = "mb-1.5 p-0 text-sm font-medium text-zinc-900 dark:text-zinc-100",
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Options = "flex flex-col gap-2 data-[orientation=horizontal]:flex-row data-[orientation=horizontal]:flex-wrap data-[orientation=horizontal]:gap-x-6",
        Horizontal = "",
        Option = "flex items-center gap-2",
        Input = "size-4 shrink-0 cursor-pointer accent-blue-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:outline-2 aria-invalid:outline-red-500",
        OptionLabel = "text-sm text-zinc-900 dark:text-zinc-100",
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly RadioGroupClasses Shadcn = new()
    {
        Root = "m-0 grid min-w-0 gap-2 border-0 p-0",
        Legend = "mb-3 p-0 text-sm leading-none font-medium",
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Options = "grid gap-3 data-[orientation=horizontal]:flex data-[orientation=horizontal]:flex-wrap data-[orientation=horizontal]:gap-x-6",
        Horizontal = "",
        Option = "flex items-center gap-3",
        Input = "aspect-square size-4 shrink-0 cursor-pointer accent-primary outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40",
        OptionLabel = "text-sm leading-none font-medium",
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public RadioGroupClasses RadioGroup { get; init; } = new();
}
