namespace Emblazor;

public sealed record SpreadsheetClasses
{
    /// <summary>The toolbar, status and notices. The theme's own are in <see cref="EmblazorTheme.Editor"/>.</summary>
    public EditorClasses? Editor { get; init; }

    public string? FormulaBar { get; init; }
    public string? CellName { get; init; }
    public string? FormulaInput { get; init; }

    /// <summary>The scrolling area. Give it a height; rows load as it scrolls.</summary>
    public string? Grid { get; init; }

    /// <summary>Row and column headers. Those of the selection have <c>data-selected</c>.</summary>
    public string? HeaderCell { get; init; }

    /// <summary>A row. While its content is on the way it has <c>data-state="loading"</c>.</summary>
    public string? Row { get; init; }

    /// <summary>
    /// A cell. Has <c>data-selected</c>, <c>data-active</c>, <c>data-taken</c> while someone else edits it and
    /// <c>data-stale</c> while a formula's result is being worked out.
    /// </summary>
    public string? Cell { get; init; }
    public string? CellEditor { get; init; }
    public string? Tabs { get; init; }

    /// <summary>A sheet's tab. The open one has <c>aria-selected="true"</c>, or <c>aria-current</c> without JavaScript.</summary>
    public string? Tab { get; init; }
    public string? TableWrapper { get; init; }

    /// <summary>The table shown without JavaScript.</summary>
    public string? Table { get; init; }
    public string? Pager { get; init; }
    public string? PagerLink { get; init; }

    internal static readonly SpreadsheetClasses Default = new()
    {
        FormulaBar = "e-sheet__bar",
        CellName = "e-sheet__name",
        FormulaInput = "e-sheet__formula",
        Grid = "e-sheet__grid",
        HeaderCell = "e-sheet__header",
        Row = "e-sheet__row",
        Cell = "e-sheet__cell",
        CellEditor = "e-sheet__editor",
        Tabs = "e-sheet__tabs",
        Tab = "e-sheet__tab",
        TableWrapper = "e-sheet__wrapper",
        Table = "e-sheet__table",
        Pager = "e-sheet__pager",
        PagerLink = "e-link",
    };

    internal static readonly SpreadsheetClasses Bootstrap = new()
    {
        FormulaBar = "d-flex border-bottom small",
        CellName = "px-2 py-1 border-end text-center e-bs-sheet-name",
        FormulaInput = "form-control form-control-sm border-0 rounded-0 shadow-none",
        Grid = "e-bs-sheet-grid",
        HeaderCell = "e-bs-sheet-header",
        Row = "e-bs-sheet-row",
        Cell = "e-bs-sheet-cell",
        CellEditor = "e-bs-sheet-editor",
        Tabs = "nav nav-pills border-top p-1 gap-1 flex-nowrap overflow-x-auto",
        Tab = "nav-link py-1 px-2 e-bs-sheet-tab",
        TableWrapper = "table-responsive",
        Table = "table table-sm table-bordered mb-0 small",
        Pager = "d-flex flex-wrap gap-3 p-2 small text-body-secondary",
        PagerLink = "link-primary",
    };

    internal static readonly SpreadsheetClasses Tailwind = new()
    {
        FormulaBar = "flex border-b border-zinc-200 dark:border-zinc-800",
        CellName = "w-20 shrink-0 border-r border-zinc-200 px-2 py-1 text-center text-zinc-500 dark:border-zinc-800 dark:text-zinc-400",
        FormulaInput = "min-w-0 flex-1 bg-transparent px-2 py-1 focus:outline-hidden",
        Grid = "h-[32rem] bg-white text-sm dark:bg-zinc-950",
        HeaderCell = "border-r border-b border-zinc-200 bg-zinc-100 px-1 text-center text-xs leading-7 font-normal text-zinc-500 data-selected:bg-blue-100 data-selected:text-blue-800 dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-400 dark:data-selected:bg-blue-950 dark:data-selected:text-blue-200",
        Row = "data-[state=loading]:after:pointer-events-none data-[state=loading]:after:absolute data-[state=loading]:after:inset-0 data-[state=loading]:after:z-2 data-[state=loading]:after:animate-[e-sheet-wipe_1.6s_ease-in-out_150ms_infinite_backwards] data-[state=loading]:after:bg-linear-to-r data-[state=loading]:after:from-transparent data-[state=loading]:after:from-25% data-[state=loading]:after:via-zinc-950/10 dark:data-[state=loading]:after:via-white/10 data-[state=loading]:after:to-transparent data-[state=loading]:after:to-75% motion-reduce:data-[state=loading]:after:animate-none",
        Cell = "border-r border-b border-zinc-200 bg-white px-1.5 leading-7 whitespace-nowrap data-[align=center]:text-center data-[align=right]:text-right data-bold:font-bold data-italic:italic data-underline:underline data-selected:bg-blue-50 data-active:outline-2 data-active:-outline-offset-2 data-active:outline-blue-600 data-taken:outline-2 data-taken:-outline-offset-2 data-taken:outline-amber-500 data-stale:text-zinc-400 dark:border-zinc-800 dark:bg-zinc-950 dark:data-selected:bg-blue-950",
        CellEditor = "border-2 border-blue-600 bg-white px-1 text-sm leading-6 shadow-lg focus:outline-hidden dark:bg-zinc-900",
        Tabs = "flex gap-1 overflow-x-auto border-t border-zinc-200 p-1 dark:border-zinc-800",
        Tab = "shrink-0 cursor-pointer rounded px-3 py-1 text-sm whitespace-nowrap text-zinc-600 hover:bg-zinc-100 aria-selected:bg-blue-100 aria-selected:font-medium aria-selected:text-blue-800 aria-[current=page]:bg-blue-100 aria-[current=page]:text-blue-800 dark:text-zinc-300 dark:hover:bg-zinc-800 dark:aria-selected:bg-blue-950 dark:aria-selected:text-blue-200 dark:aria-[current=page]:bg-blue-950 dark:aria-[current=page]:text-blue-200",
        TableWrapper = "max-h-[32rem] overflow-auto",
        Table = "border-collapse text-sm",
        Pager = "flex flex-wrap gap-4 border-t border-zinc-200 p-2 text-xs text-zinc-500 dark:border-zinc-800 dark:text-zinc-400",
        PagerLink = "text-blue-600 underline dark:text-blue-400",
    };

    internal static readonly SpreadsheetClasses Shadcn = new()
    {
        FormulaBar = "flex border-b",
        CellName = "w-20 shrink-0 border-r px-2 py-1 text-center text-muted-foreground",
        FormulaInput = "min-w-0 flex-1 bg-transparent px-2 py-1 focus:outline-hidden",
        Grid = "h-[32rem] bg-background text-sm",
        HeaderCell = "border-r border-b bg-muted px-1 text-center text-xs leading-7 font-normal text-muted-foreground data-selected:bg-accent data-selected:font-medium data-selected:text-accent-foreground",
        Row = "data-[state=loading]:after:pointer-events-none data-[state=loading]:after:absolute data-[state=loading]:after:inset-0 data-[state=loading]:after:z-2 data-[state=loading]:after:animate-[e-sheet-wipe_1.6s_ease-in-out_150ms_infinite_backwards] data-[state=loading]:after:bg-linear-to-r data-[state=loading]:after:from-transparent data-[state=loading]:after:from-25% data-[state=loading]:after:via-foreground/10 data-[state=loading]:after:to-transparent data-[state=loading]:after:to-75% motion-reduce:data-[state=loading]:after:animate-none",
        Cell = "border-r border-b bg-background px-1.5 leading-7 whitespace-nowrap data-[align=center]:text-center data-[align=right]:text-right data-bold:font-bold data-italic:italic data-underline:underline data-selected:bg-accent data-active:outline-2 data-active:-outline-offset-2 data-active:outline-primary data-taken:outline-2 data-taken:-outline-offset-2 data-taken:outline-destructive data-stale:text-muted-foreground",
        CellEditor = "border-2 border-primary bg-background px-1 text-sm leading-6 shadow-md focus:outline-hidden",
        Tabs = "flex gap-1 overflow-x-auto border-t p-1",
        Tab = "shrink-0 cursor-pointer rounded-md px-3 py-1 text-sm whitespace-nowrap text-muted-foreground hover:bg-accent aria-selected:bg-accent aria-selected:font-medium aria-selected:text-accent-foreground aria-[current=page]:bg-accent aria-[current=page]:text-accent-foreground",
        TableWrapper = "max-h-[32rem] overflow-auto",
        Table = "border-collapse text-sm",
        Pager = "flex flex-wrap gap-4 border-t p-2 text-xs text-muted-foreground",
        PagerLink = "text-primary underline underline-offset-4",
    };
}

public sealed partial record EmblazorTheme
{
    public SpreadsheetClasses Spreadsheet { get; init; } = new();
}
