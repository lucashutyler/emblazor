namespace Emblazor;

/// <summary>
/// The parts of an <see cref="EDocumentEditor"/>, and of any text written with it. Classes go on the same parts in the
/// editor and in the page shown without JavaScript.
/// </summary>
public sealed record DocumentClasses
{
    /// <summary>The toolbar, status and notices. Takes its theme classes from <see cref="EmblazorTheme.Editor"/>.</summary>
    public EditorClasses? Editor { get; init; }

    /// <summary>The scrolling area around the text.</summary>
    public string? Page { get; init; }

    /// <summary>The text itself, as wide as a line should be.</summary>
    public string? Content { get; init; }

    /// <summary>The handle beside a block, to drag it by.</summary>
    public string? Handle { get; init; }

    /// <summary>Any block somebody else is editing has <c>data-taken</c>, with their name.</summary>
    public string? Paragraph { get; init; }

    /// <summary>Has <c>data-level</c>, from 1 to 6.</summary>
    public string? Heading { get; init; }

    /// <summary>Has <c>data-list</c>: bullet, numbered or check.</summary>
    public string? List { get; init; }
    public string? ListItem { get; init; }
    public string? Quote { get; init; }
    public string? CodeBlock { get; init; }
    public string? InlineCode { get; init; }
    public string? Link { get; init; }
    public string? Figure { get; init; }
    public string? Image { get; init; }
    public string? Table { get; init; }
    public string? TableCell { get; init; }
    public string? TableHeaderCell { get; init; }
    public string? Divider { get; init; }

    internal static readonly DocumentClasses Default = new()
    {
        Page = "e-document__page",
        Content = "e-document__content",
        Handle = "e-document__handle",
        Paragraph = "e-document__p",
        Heading = "e-document__h",
        List = "e-document__list",
        ListItem = "e-document__item",
        Quote = "e-document__quote",
        CodeBlock = "e-document__pre",
        InlineCode = "e-document__code",
        Link = "e-link",
        Figure = "e-document__figure",
        Image = "e-document__img",
        Table = "e-document__table",
        TableCell = "e-document__cell",
        TableHeaderCell = "e-document__cell e-document__cell--header",
        Divider = "e-document__hr",
    };

    internal static readonly DocumentClasses Bootstrap = new()
    {
        Page = "e-bs-document-page",
        Content = "e-bs-document-content",
        Handle = "btn btn-sm btn-outline-secondary border-0 px-1 py-0 e-bs-document-handle",
        Paragraph = "mb-3 e-bs-document-block",
        Heading = "mt-4 mb-2 fw-semibold e-bs-document-block e-bs-document-heading",
        List = "mb-3",
        ListItem = "mb-1 e-bs-document-block",
        Quote = "blockquote border-start border-4 ps-3 mb-3 text-body-secondary e-bs-document-block",
        CodeBlock = "bg-body-tertiary border rounded p-3 mb-3 e-bs-document-block",
        InlineCode = "bg-body-tertiary rounded px-1",
        Link = "link-primary",
        Figure = "mb-3 e-bs-document-block",
        Image = "img-fluid rounded",
        Table = "table table-bordered mb-3 e-bs-document-block",
        TableCell = "align-top",
        TableHeaderCell = "align-top table-active",
        Divider = "my-4 e-bs-document-block",
    };

    private const string TailwindTaken = " data-taken:outline-2 data-taken:outline-offset-4 data-taken:outline-amber-400";

    internal static readonly DocumentClasses Tailwind = new()
    {
        Page = "h-[40rem] overflow-auto bg-zinc-100 px-4 py-8 dark:bg-zinc-900",
        Content = "mx-auto max-w-3xl rounded-sm bg-white px-12 py-14 text-base leading-7 shadow-sm focus-visible:outline-hidden max-sm:px-6 dark:bg-zinc-950",
        Handle = "rounded px-1 text-zinc-400 hover:bg-zinc-100 hover:text-zinc-700 dark:hover:bg-zinc-800 dark:hover:text-zinc-200",
        Paragraph = "mb-4 data-[align=center]:text-center data-[align=right]:text-right" + TailwindTaken,
        Heading = "mt-8 mb-3 font-semibold tracking-tight first:mt-0 data-[align=center]:text-center data-[align=right]:text-right data-[level=1]:text-3xl data-[level=2]:text-2xl data-[level=3]:text-xl data-[level=4]:text-lg" + TailwindTaken,
        List = "mb-4 ps-6 data-[list=bullet]:list-disc data-[list=check]:list-none data-[list=numbered]:list-decimal",
        ListItem = "mb-1" + TailwindTaken,
        Quote = "mb-4 border-s-4 border-zinc-300 ps-4 text-zinc-600 italic dark:border-zinc-700 dark:text-zinc-400" + TailwindTaken,
        CodeBlock = "mb-4 overflow-x-auto rounded-md bg-zinc-100 p-4 font-mono text-sm dark:bg-zinc-900" + TailwindTaken,
        InlineCode = "rounded bg-zinc-100 px-1 py-0.5 font-mono text-[0.875em] dark:bg-zinc-800",
        Link = "text-blue-600 underline underline-offset-2 dark:text-blue-400",
        Figure = "mb-4 data-[align=center]:text-center data-[align=right]:text-right" + TailwindTaken,
        Image = "inline-block h-auto max-w-full rounded",
        Table = "mb-4 w-full border-collapse text-sm" + TailwindTaken,
        TableCell = "border border-zinc-300 px-3 py-1.5 text-start align-top dark:border-zinc-700",
        TableHeaderCell = "border border-zinc-300 bg-zinc-100 px-3 py-1.5 text-start align-top font-semibold dark:border-zinc-700 dark:bg-zinc-900",
        Divider = "my-8 border-zinc-300 dark:border-zinc-700" + TailwindTaken,
    };

    private const string ShadcnTaken = " data-taken:outline-2 data-taken:outline-offset-4 data-taken:outline-ring";

    internal static readonly DocumentClasses Shadcn = new()
    {
        Page = "h-[40rem] overflow-auto bg-muted/40 px-4 py-8",
        Content = "mx-auto max-w-3xl rounded-sm border bg-background px-12 py-14 text-base leading-7 shadow-xs focus-visible:outline-hidden max-sm:px-6",
        Handle = "rounded px-1 text-muted-foreground hover:bg-accent hover:text-accent-foreground",
        Paragraph = "mb-4 data-[align=center]:text-center data-[align=right]:text-right" + ShadcnTaken,
        Heading = "mt-8 mb-3 font-semibold tracking-tight first:mt-0 data-[align=center]:text-center data-[align=right]:text-right data-[level=1]:text-3xl data-[level=2]:text-2xl data-[level=3]:text-xl data-[level=4]:text-lg" + ShadcnTaken,
        List = "mb-4 ps-6 data-[list=bullet]:list-disc data-[list=check]:list-none data-[list=numbered]:list-decimal",
        ListItem = "mb-1" + ShadcnTaken,
        Quote = "mb-4 border-s-2 ps-4 text-muted-foreground italic" + ShadcnTaken,
        CodeBlock = "mb-4 overflow-x-auto rounded-md bg-muted p-4 font-mono text-sm" + ShadcnTaken,
        InlineCode = "rounded bg-muted px-1 py-0.5 font-mono text-[0.875em]",
        Link = "text-primary underline underline-offset-4",
        Figure = "mb-4 data-[align=center]:text-center data-[align=right]:text-right" + ShadcnTaken,
        Image = "inline-block h-auto max-w-full rounded-md",
        Table = "mb-4 w-full border-collapse text-sm" + ShadcnTaken,
        TableCell = "border px-3 py-1.5 text-start align-top",
        TableHeaderCell = "border bg-muted px-3 py-1.5 text-start align-top font-semibold",
        Divider = "my-8 border-border" + ShadcnTaken,
    };
}

public sealed partial record EmblazorTheme
{
    public DocumentClasses Document { get; init; } = new();
}
