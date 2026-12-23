namespace Emblazor;

public sealed record StepperClasses
{
    public string? Root { get; init; }

    /// <summary>The step indicator, an ordered list.</summary>
    public string? List { get; init; }

    /// <summary>One step. Has <c>data-state</c> <c>complete</c>, <c>current</c> or <c>upcoming</c>.</summary>
    public string? Item { get; init; }

    /// <summary>A step's link, or its text when it can't be visited. The current one has <c>aria-current="step"</c>.</summary>
    public string? Link { get; init; }

    /// <summary>The step's number, or a check mark once complete.</summary>
    public string? Indicator { get; init; }

    public string? Content { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    /// <summary>The current step's content.</summary>
    public string? Panel { get; init; }

    public string? Footer { get; init; }

    /// <summary>The "Step 2 of 3" text.</summary>
    public string? Status { get; init; }

    public string? BackButton { get; init; }

    /// <summary>The Next and Finish button.</summary>
    public string? NextButton { get; init; }

    internal static readonly StepperClasses Default = new()
    {
        Root = "e-stepper",
        List = "e-stepper__list",
        Item = "e-stepper__item",
        Link = "e-stepper__link",
        Indicator = "e-stepper__indicator",
        Content = "e-stepper__text",
        Title = "e-stepper__title",
        Description = "e-stepper__description",
        Panel = "e-stepper__panel",
        Footer = "e-stepper__footer",
        Status = "e-stepper__status",
        BackButton = "e-stepper__back",
        NextButton = "e-stepper__next",
    };

    internal static readonly StepperClasses Bootstrap = new()
    {
        Root = "e-bs-stepper d-grid gap-4",
        List = "list-unstyled d-flex flex-wrap gap-4 mb-0",
        Item = "d-flex align-items-center",
        Link = "e-bs-stepper__link d-flex align-items-center gap-2 text-decoration-none rounded",
        Indicator = "e-bs-stepper__indicator d-inline-flex align-items-center justify-content-center rounded-circle fw-semibold small flex-shrink-0",
        Content = "d-flex flex-column lh-sm",
        Title = "fw-medium",
        Description = "small text-body-secondary",
        Panel = "",
        Footer = "d-flex align-items-center gap-2",
        Status = "small text-body-secondary ms-auto",
        BackButton = "e-bs-stepper__back",
        NextButton = "e-bs-stepper__next",
    };

    internal static readonly StepperClasses Tailwind = new()
    {
        Root = "grid gap-6",
        List = "flex flex-wrap items-start gap-x-8 gap-y-3",
        Item = "group flex items-center",
        Link = "flex items-center gap-3 rounded-md text-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600",
        Indicator = "inline-flex size-8 shrink-0 items-center justify-center rounded-full border border-zinc-300 text-sm font-semibold text-zinc-500 group-data-[state=complete]:border-blue-600 group-data-[state=complete]:text-blue-600 group-data-[state=current]:border-blue-600 group-data-[state=current]:bg-blue-600 group-data-[state=current]:text-white dark:border-zinc-700 dark:text-zinc-400 dark:group-data-[state=complete]:border-blue-400 dark:group-data-[state=complete]:text-blue-400 dark:group-data-[state=current]:border-blue-500 dark:group-data-[state=current]:bg-blue-500",
        Content = "grid",
        Title = "font-medium text-zinc-900 group-data-[state=upcoming]:text-zinc-500 dark:text-zinc-100 dark:group-data-[state=upcoming]:text-zinc-400",
        Description = "text-xs text-zinc-500 dark:text-zinc-400",
        Panel = "focus-visible:outline-hidden",
        Footer = "flex items-center gap-2",
        Status = "ms-auto text-sm text-zinc-500 dark:text-zinc-400",
        BackButton = "no-underline",
        NextButton = "no-underline",
    };

    internal static readonly StepperClasses Shadcn = new()
    {
        Root = "grid gap-6",
        List = "flex flex-wrap items-start gap-x-8 gap-y-3",
        Item = "group flex items-center",
        Link = "flex items-center gap-3 rounded-md text-sm focus-visible:outline-hidden focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Indicator = "inline-flex size-8 shrink-0 items-center justify-center rounded-full border text-sm font-medium text-muted-foreground group-data-[state=complete]:border-primary group-data-[state=complete]:text-primary group-data-[state=current]:border-primary group-data-[state=current]:bg-primary group-data-[state=current]:text-primary-foreground",
        Content = "grid",
        Title = "font-medium group-data-[state=upcoming]:text-muted-foreground",
        Description = "text-xs text-muted-foreground",
        Panel = "focus-visible:outline-hidden",
        Footer = "flex items-center gap-2",
        Status = "ms-auto text-sm text-muted-foreground",
        BackButton = "no-underline",
        NextButton = "no-underline",
    };
}

public partial record EmblazorTheme
{
    public StepperClasses Stepper { get; init; } = new();
}
