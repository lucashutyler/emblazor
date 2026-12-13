namespace KindlingUI;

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

    public string? Text { get; init; }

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
        Root = "k-stepper",
        List = "k-stepper__list",
        Item = "k-stepper__item",
        Link = "k-stepper__link",
        Indicator = "k-stepper__indicator",
        Text = "k-stepper__text",
        Title = "k-stepper__title",
        Description = "k-stepper__description",
        Panel = "k-stepper__panel",
        Footer = "k-stepper__footer",
        Status = "k-stepper__status",
        BackButton = "k-btn k-btn--outline k-btn--md",
        NextButton = "k-btn k-btn--primary k-btn--md",
    };

    internal static readonly StepperClasses Bootstrap = new()
    {
        Root = "k-bs-stepper d-grid gap-4",
        List = "list-unstyled d-flex flex-wrap gap-4 mb-0",
        Item = "d-flex align-items-center",
        Link = "k-bs-stepper__link d-flex align-items-center gap-2 text-decoration-none rounded",
        Indicator = "k-bs-stepper__indicator d-inline-flex align-items-center justify-content-center rounded-circle fw-semibold small flex-shrink-0",
        Text = "d-flex flex-column lh-sm",
        Title = "fw-medium",
        Description = "small text-body-secondary",
        Panel = "",
        Footer = "d-flex align-items-center gap-2",
        Status = "small text-body-secondary ms-auto",
        BackButton = "btn btn-outline-secondary",
        NextButton = "btn btn-primary",
    };

    internal static readonly StepperClasses Tailwind = new()
    {
        Root = "grid gap-6",
        List = "flex flex-wrap items-start gap-x-8 gap-y-3",
        Item = "group flex items-center",
        Link = "flex items-center gap-3 rounded-md text-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600",
        Indicator = "inline-flex size-8 shrink-0 items-center justify-center rounded-full border border-zinc-300 text-sm font-semibold text-zinc-500 group-data-[state=complete]:border-blue-600 group-data-[state=complete]:text-blue-600 group-data-[state=current]:border-blue-600 group-data-[state=current]:bg-blue-600 group-data-[state=current]:text-white dark:border-zinc-700 dark:text-zinc-400 dark:group-data-[state=complete]:border-blue-400 dark:group-data-[state=complete]:text-blue-400 dark:group-data-[state=current]:border-blue-500 dark:group-data-[state=current]:bg-blue-500",
        Text = "grid",
        Title = "font-medium text-zinc-900 group-data-[state=upcoming]:text-zinc-500 dark:text-zinc-100 dark:group-data-[state=upcoming]:text-zinc-400",
        Description = "text-xs text-zinc-500 dark:text-zinc-400",
        Panel = "outline-none",
        Footer = "flex items-center gap-2",
        Status = "ml-auto text-sm text-zinc-500 dark:text-zinc-400",
        BackButton = "inline-flex h-9 items-center justify-center rounded-md border border-zinc-300 bg-white px-4 text-sm font-medium text-zinc-900 shadow-sm hover:bg-zinc-50 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100 dark:hover:bg-zinc-800",
        NextButton = "inline-flex h-9 cursor-pointer items-center justify-center rounded-md bg-blue-600 px-4 text-sm font-medium text-white shadow-sm hover:bg-blue-700 data-[pending]:opacity-80 dark:bg-blue-500 dark:hover:bg-blue-400",
    };

    internal static readonly StepperClasses Shadcn = new()
    {
        Root = "grid gap-6",
        List = "flex flex-wrap items-start gap-x-8 gap-y-3",
        Item = "group flex items-center",
        Link = "flex items-center gap-3 rounded-md text-sm outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Indicator = "inline-flex size-8 shrink-0 items-center justify-center rounded-full border text-sm font-medium text-muted-foreground group-data-[state=complete]:border-primary group-data-[state=complete]:text-primary group-data-[state=current]:border-primary group-data-[state=current]:bg-primary group-data-[state=current]:text-primary-foreground",
        Text = "grid",
        Title = "font-medium group-data-[state=upcoming]:text-muted-foreground",
        Description = "text-xs text-muted-foreground",
        Panel = "outline-none",
        Footer = "flex items-center gap-2",
        Status = "ml-auto text-sm text-muted-foreground",
        BackButton = "inline-flex h-9 items-center justify-center rounded-md border bg-background px-4 text-sm font-medium shadow-xs hover:bg-accent hover:text-accent-foreground dark:border-input dark:bg-input/30 dark:hover:bg-input/50",
        NextButton = "inline-flex h-9 cursor-pointer items-center justify-center rounded-md bg-primary px-4 text-sm font-medium text-primary-foreground shadow-xs hover:bg-primary/90 data-[pending]:opacity-80",
    };
}

public partial record KindlingTheme
{
    public StepperClasses Stepper { get; init; } = new();
}
