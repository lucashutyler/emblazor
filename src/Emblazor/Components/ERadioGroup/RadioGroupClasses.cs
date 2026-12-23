namespace Emblazor;

public sealed record RadioGroupClasses
{
    /// <summary>The <c>fieldset</c>.</summary>
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }

    /// <summary>The element around the options. It carries <c>data-orientation</c>.</summary>
    public string? List { get; init; }


    /// <summary>The element around one radio and its label.</summary>
    public string? Option { get; init; }
    public string? Input { get; init; }
    public string? OptionLabel { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly RadioGroupClasses Default = new()
    {
        Root = "e-field e-radio-group",
        Label = "e-field__label e-radio-group__legend",
        List = "e-radio-group__options",
        Option = "e-choice",
        Input = "e-radio",
        OptionLabel = "e-choice__text",
    };

    internal static readonly RadioGroupClasses Bootstrap = new()
    {
        Label = "form-label fs-6",
        List = "e-bs-radio-group__list",
        Option = "form-check",
        Input = "form-check-input",
        OptionLabel = "form-check-label",
    };

    internal static readonly RadioGroupClasses Tailwind = new()
    {
        Root = "m-0 grid min-w-0 gap-1.5 border-0 p-0",
        Label = "mb-1.5 p-0 text-sm font-medium text-zinc-900 dark:text-zinc-100",
        List = "flex flex-col gap-2 data-[orientation=horizontal]:flex-row data-[orientation=horizontal]:flex-wrap data-[orientation=horizontal]:gap-x-6",
        Option = "flex items-center gap-2",
        Input = "size-4 shrink-0 cursor-pointer accent-blue-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:outline-2 aria-invalid:outline-red-500",
        OptionLabel = "text-sm text-zinc-900 dark:text-zinc-100",
    };

    internal static readonly RadioGroupClasses Shadcn = new()
    {
        Root = "m-0 grid min-w-0 gap-2 border-0 p-0",
        Label = "mb-3 p-0 text-sm leading-none font-medium",
        List = "grid gap-3 data-[orientation=horizontal]:flex data-[orientation=horizontal]:flex-wrap data-[orientation=horizontal]:gap-x-6",
        Option = "flex items-center gap-3",
        Input = "aspect-square size-4 shrink-0 cursor-pointer accent-primary focus-visible:outline-hidden focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40",
        OptionLabel = "text-sm leading-none font-medium",
    };
}

public partial record EmblazorTheme
{
    public RadioGroupClasses RadioGroup { get; init; } = new();
}
