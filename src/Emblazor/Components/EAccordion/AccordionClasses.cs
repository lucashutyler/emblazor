namespace Emblazor;

/// <summary>
/// Slots of <see cref="EAccordion"/> and <see cref="EAccordionItem"/>. Each item is a <c>&lt;details&gt;</c>, so an
/// expanded item matches <c>[open]</c>.
/// </summary>
public sealed record AccordionClasses
{
    public string? Root { get; init; }

    /// <summary>An item's <c>&lt;details&gt;</c> element.</summary>
    public string? Item { get; init; }

    /// <summary>An item's <c>&lt;summary&gt;</c>, which toggles it.</summary>
    public string? Trigger { get; init; }

    public string? Title { get; init; }

    /// <summary>The chevron in the trigger. It points down.</summary>
    public string? Chevron { get; init; }

    public string? Panel { get; init; }

    internal static readonly AccordionClasses Default = new()
    {
        Root = "e-accordion",
        Item = "e-accordion__item",
        Trigger = "e-accordion__trigger",
        Title = "e-accordion__title",
        Chevron = "e-accordion__chevron",
        Panel = "e-accordion__content",
    };

    internal static readonly AccordionClasses Bootstrap = new()
    {
        Root = "accordion e-bs-accordion",
        Item = "accordion-item",
        Trigger = "accordion-button",
        Title = "",
        Chevron = "d-none",
        Panel = "accordion-body",
    };

    internal static readonly AccordionClasses Tailwind = new()
    {
        Root = "divide-y divide-zinc-200 overflow-hidden rounded-lg border border-zinc-200 bg-white text-zinc-900 dark:divide-zinc-800 dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100",
        Item = "",
        Trigger = "flex cursor-pointer select-none items-center justify-between gap-4 px-4 py-3 text-sm font-medium hover:bg-zinc-50 focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-blue-600 dark:hover:bg-zinc-800/60",
        Title = "text-start",
        Chevron = "size-4 shrink-0 text-zinc-500 transition-transform duration-200 [[open]>summary>&]:rotate-180 dark:text-zinc-400",
        Panel = "px-4 pb-4 text-sm text-zinc-600 dark:text-zinc-400",
    };

    internal static readonly AccordionClasses Shadcn = new()
    {
        Root = "w-full",
        Item = "border-b last:border-b-0",
        Trigger = "flex flex-1 cursor-pointer items-start justify-between gap-4 rounded-md py-4 text-start text-sm font-medium transition-all focus-visible:outline-hidden hover:underline focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Title = "",
        Chevron = "pointer-events-none size-4 shrink-0 translate-y-0.5 text-muted-foreground transition-transform duration-200 [[open]>summary>&]:rotate-180",
        Panel = "pt-0 pb-4 text-sm",
    };
}

public partial record EmblazorTheme
{
    public AccordionClasses Accordion { get; init; } = new();
}
