namespace Emblazor;

/// <summary>The parts around a presentation's slides. What is on a slide looks the way its author set it, in every theme.</summary>
public sealed record DeckClasses
{
    /// <summary>The toolbar, status and notices. Takes its theme classes from <see cref="EmblazorTheme.Editor"/>.</summary>
    public EditorClasses? Editor { get; init; }

    /// <summary>Holds the list of slides and the stage, side by side.</summary>
    public string? Body { get; init; }
    public string? SlideList { get; init; }

    /// <summary>A slide in the list. The open one has <c>aria-selected="true"</c>.</summary>
    public string? SlideItem { get; init; }

    /// <summary>The area around the slide being edited.</summary>
    public string? Stage { get; init; }

    /// <summary>The slide itself, wherever it's shown: its color and text color when it doesn't set its own.</summary>
    public string? Slide { get; init; }
    public string? Notes { get; init; }

    /// <summary>Holds the slides as shown without JavaScript and when printed.</summary>
    public string? Pages { get; init; }

    /// <summary>A slide's notes below it, without JavaScript.</summary>
    public string? PrintedNotes { get; init; }

    internal static readonly DeckClasses Default = new()
    {
        Body = "e-deck__body",
        SlideList = "e-deck__list",
        SlideItem = "e-deck__item",
        Stage = "e-deck__stage",
        Slide = "e-deck__slide",
        Notes = "e-deck__notes",
        Pages = "e-deck__pages",
        PrintedNotes = "e-deck__printed-notes",
    };

    internal static readonly DeckClasses Bootstrap = new()
    {
        Body = "e-bs-deck-body",
        SlideList = "border-end p-2 e-bs-deck-list",
        SlideItem = "d-flex gap-2 p-1 rounded e-bs-deck-item",
        Stage = "bg-body-tertiary p-4 e-bs-deck-stage",
        Slide = "e-bs-deck-slide shadow-sm",
        Notes = "form-control border-0 border-top rounded-0 shadow-none",
        Pages = "d-grid gap-4 p-4 bg-body-tertiary",
        PrintedNotes = "mt-2 mb-0 small text-body-secondary",
    };

    internal static readonly DeckClasses Tailwind = new()
    {
        Body = "grid h-[34rem] grid-cols-[11rem_minmax(0,1fr)] max-sm:h-auto max-sm:grid-cols-1",
        SlideList = "flex flex-col gap-1 overflow-auto border-e border-zinc-200 p-2 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-blue-500 max-sm:h-28 max-sm:flex-row max-sm:border-e-0 max-sm:border-b dark:border-zinc-800",
        SlideItem = "flex cursor-pointer gap-2 rounded p-1.5 text-xs text-zinc-500 hover:bg-zinc-100 aria-selected:bg-blue-100 aria-selected:text-blue-800 max-sm:w-32 max-sm:shrink-0 dark:text-zinc-400 dark:hover:bg-zinc-900 dark:aria-selected:bg-blue-950 dark:aria-selected:text-blue-200",
        Stage = "overflow-hidden bg-zinc-100 p-6 dark:bg-zinc-900",
        Slide = "bg-white text-zinc-900 shadow-sm",
        Notes = "block w-full resize-y border-t border-zinc-200 bg-transparent px-3 py-2 text-sm focus-visible:outline-hidden dark:border-zinc-800",
        Pages = "grid gap-6 bg-zinc-100 p-6 dark:bg-zinc-900",
        PrintedNotes = "mt-2 text-sm whitespace-pre-wrap text-zinc-500 dark:text-zinc-400",
    };

    internal static readonly DeckClasses Shadcn = new()
    {
        Body = "grid h-[34rem] grid-cols-[11rem_minmax(0,1fr)] max-sm:h-auto max-sm:grid-cols-1",
        SlideList = "flex flex-col gap-1 overflow-auto border-e p-2 focus-visible:ring-[3px] focus-visible:ring-ring/50 focus-visible:outline-hidden focus-visible:ring-inset max-sm:h-28 max-sm:flex-row max-sm:border-e-0 max-sm:border-b",
        SlideItem = "flex cursor-pointer gap-2 rounded-md p-1.5 text-xs text-muted-foreground hover:bg-accent aria-selected:bg-accent aria-selected:text-accent-foreground max-sm:w-32 max-sm:shrink-0",
        Stage = "overflow-hidden bg-muted/40 p-6",
        Slide = "bg-white text-black shadow-sm",
        Notes = "block w-full resize-y border-t bg-transparent px-3 py-2 text-sm focus-visible:outline-hidden placeholder:text-muted-foreground",
        Pages = "grid gap-6 bg-muted/40 p-6",
        PrintedNotes = "mt-2 text-sm whitespace-pre-wrap text-muted-foreground",
    };
}

public sealed partial record EmblazorTheme
{
    public DeckClasses Deck { get; init; } = new();
}
