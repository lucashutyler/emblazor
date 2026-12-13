namespace KindlingUI;

public sealed record CardClasses
{
    /// <summary>The card. It has <c>data-interactive</c> when <c>Href</c> makes the whole card a link.</summary>
    public string? Root { get; init; }
    public string? Header { get; init; }
    public string? Title { get; init; }

    /// <summary>The title's link when the card has an <c>Href</c>. Its <c>::after</c> stretches over the card so the whole card is clickable.</summary>
    public string? Link { get; init; }
    public string? Description { get; init; }

    /// <summary>Holds the <c>Actions</c>, at the end of the header.</summary>
    public string? Actions { get; init; }
    public string? Body { get; init; }
    public string? Footer { get; init; }

    internal static readonly CardClasses Default = new()
    {
        Root = "k-card",
        Header = "k-card__header",
        Title = "k-card__title",
        Link = "k-card__link",
        Description = "k-card__description",
        Actions = "k-card__actions",
        Body = "k-card__body",
        Footer = "k-card__footer",
    };

    internal static readonly CardClasses Bootstrap = new()
    {
        Root = "card",
        Header = "card-body pb-0 k-bs-card-header",
        Title = "card-title h5 mb-0",
        Link = "stretched-link link-body-emphasis text-decoration-none",
        Description = "card-text text-body-secondary small mb-0",
        Actions = "",
        Body = "card-body",
        Footer = "card-footer d-flex flex-wrap align-items-center gap-2",
    };

    internal static readonly CardClasses Tailwind = new()
    {
        Root = "flex flex-col gap-6 rounded-xl border border-zinc-200 bg-white py-6 text-zinc-900 shadow-sm dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100 data-[interactive]:transition-shadow data-[interactive]:hover:shadow-md",
        Header = "grid auto-rows-min items-start justify-items-start gap-1.5 px-6 has-data-[k-card-actions]:grid-cols-[1fr_auto]",
        Title = "text-base leading-snug font-semibold",
        Link = "outline-none focus-visible:after:rounded-xl focus-visible:after:ring-2 focus-visible:after:ring-blue-600",
        Description = "text-sm text-zinc-500 dark:text-zinc-400",
        Actions = "col-start-2 row-span-2 row-start-1 self-start justify-self-end",
        Body = "px-6 text-sm",
        Footer = "flex items-center gap-2 px-6",
    };

    internal static readonly CardClasses Shadcn = new()
    {
        Root = "flex flex-col gap-6 rounded-xl border bg-card py-6 text-card-foreground shadow-sm data-[interactive]:transition-colors data-[interactive]:hover:bg-accent/50",
        Header = "grid auto-rows-min items-start justify-items-start gap-1.5 px-6 has-data-[k-card-actions]:grid-cols-[1fr_auto]",
        Title = "leading-none font-semibold",
        Link = "outline-none focus-visible:after:rounded-xl focus-visible:after:ring-[3px] focus-visible:after:ring-ring/50",
        Description = "text-sm text-muted-foreground",
        Actions = "col-start-2 row-span-2 row-start-1 self-start justify-self-end",
        Body = "px-6",
        Footer = "flex items-center gap-2 px-6",
    };
}

public partial record KindlingTheme
{
    public CardClasses Card { get; init; } = new();
}
