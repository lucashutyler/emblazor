namespace Emblazor;

public sealed record GridClasses
{
    public string? Root { get; init; }
    public string? Toolbar { get; init; }
    public string? ToolbarButton { get; init; }
    public string? Summary { get; init; }
    public string? TableWrapper { get; init; }
    public string? Table { get; init; }
    public string? Caption { get; init; }
    public string? Head { get; init; }
    public string? HeaderRow { get; init; }
    public string? HeaderCell { get; init; }
    public string? SortButton { get; init; }
    public string? SortIcon { get; init; }
    public string? FilterRow { get; init; }
    public string? FilterCell { get; init; }
    public string? FilterInput { get; init; }
    public string? Body { get; init; }
    public string? Row { get; init; }
    public string? Cell { get; init; }
    public string? EditableCell { get; init; }
    public string? Editor { get; init; }
    public string? EditorError { get; init; }
    public string? SelectCell { get; init; }
    public string? Checkbox { get; init; }
    public string? ActionsCell { get; init; }
    public string? ActionButton { get; init; }
    public string? Empty { get; init; }
    public string? LoadError { get; init; }

    /// <summary>The row shown when there is nothing to list, or the items couldn't be loaded.</summary>
    public string? EmptyRow { get; init; }

    /// <summary>The row shown when filtering leaves nothing.</summary>
    public string? NoMatchesRow { get; init; }

    /// <summary>The submit button that saves a selection without JavaScript.</summary>
    public string? SaveButton { get; init; }

    /// <summary>Added to the root of the grid's own pagination.</summary>
    public string? Pagination { get; init; }
    public string? Footer { get; init; }
    public string? ResizeHandle { get; init; }
    public string? ColumnPicker { get; init; }
    public string? ColumnPickerItem { get; init; }

    internal static readonly GridClasses Default = new()
    {
        Root = "e-grid",
        Toolbar = "e-grid__toolbar",
        ToolbarButton = "",
        Summary = "e-grid__summary",
        TableWrapper = "e-grid__wrapper",
        Table = "e-grid__table",
        Caption = "e-grid__caption",
        Head = "e-grid__head",
        HeaderRow = "e-grid__header-row",
        HeaderCell = "e-grid__th",
        SortButton = "e-grid__sort",
        SortIcon = "e-grid__sort-icon",
        FilterRow = "e-grid__filter-row",
        FilterCell = "e-grid__filter-cell",
        FilterInput = "e-input e-grid__filter",
        Body = "e-grid__body",
        Row = "e-grid__row",
        Cell = "e-grid__td",
        EditableCell = "e-grid__td--editable",
        Editor = "e-input e-grid__editor",
        EditorError = "e-grid__editor-error",
        SelectCell = "e-grid__select",
        Checkbox = "e-checkbox",
        ActionsCell = "e-grid__actions",
        ActionButton = "e-grid__action",
        Empty = "e-grid__empty",
        LoadError = "e-grid__error",
        Footer = "e-grid__footer",
        ResizeHandle = "e-grid__resize",
        ColumnPicker = "e-grid__columns",
        ColumnPickerItem = "e-grid__column-option",
        SaveButton = "e-grid__save",
        EmptyRow = "e-grid__empty-row",
        NoMatchesRow = "e-grid__no-matches",
        Pagination = "e-grid__pagination",
    };

    internal static readonly GridClasses Bootstrap = new()
    {
        Root = "e-bs-grid",
        Toolbar = "d-flex flex-wrap align-items-center gap-2 mb-2",
        ToolbarButton = "",
        Summary = "text-body-secondary small ms-auto",
        TableWrapper = "table-responsive border rounded",
        Table = "table table-hover align-middle mb-0",
        Caption = "caption-top px-2",
        Head = "",
        HeaderRow = "",
        HeaderCell = "text-nowrap",
        SortButton = "btn btn-link p-0 border-0 text-reset text-decoration-none fw-semibold d-inline-flex align-items-center gap-1",
        SortIcon = "small opacity-50",
        FilterRow = "",
        FilterCell = "py-1",
        FilterInput = "form-control form-control-sm",
        Body = "",
        Row = "",
        Cell = "",
        EditableCell = "",
        Editor = "form-control form-control-sm",
        EditorError = "invalid-feedback d-block",
        SelectCell = "",
        Checkbox = "form-check-input",
        ActionsCell = "text-end text-nowrap",
        ActionButton = "",
        Empty = "text-center text-body-secondary py-4",
        LoadError = "alert alert-danger mb-0",
        Footer = "d-flex flex-wrap align-items-center justify-content-between gap-2",
        ResizeHandle = "",
        ColumnPicker = "dropdown-menu p-2 shadow",
        ColumnPickerItem = "form-check mb-1",
        SaveButton = "mt-2",
        EmptyRow = "e-bs-grid__empty-row",
        NoMatchesRow = "e-bs-grid__no-matches",
        Pagination = "ms-auto",
    };

    internal static readonly GridClasses Tailwind = new()
    {
        Root = "grid gap-3",
        Toolbar = "flex flex-wrap items-center gap-2",
        ToolbarButton = "",
        Summary = "ml-auto text-sm text-zinc-500 dark:text-zinc-400",
        TableWrapper = "overflow-x-auto rounded-lg border border-zinc-200 dark:border-zinc-800",
        Table = "w-full caption-bottom border-collapse text-sm",
        Caption = "mt-2 text-sm text-zinc-500 dark:text-zinc-400",
        Head = "bg-zinc-50 dark:bg-zinc-900",
        HeaderRow = "border-b border-zinc-200 dark:border-zinc-800",
        HeaderCell = "h-10 px-3 text-left align-middle font-medium whitespace-nowrap text-zinc-600 dark:text-zinc-300 data-[align=end]:text-right data-[align=center]:text-center",
        SortButton = "inline-flex items-center gap-1 rounded font-medium hover:text-zinc-900 dark:hover:text-white cursor-pointer",
        SortIcon = "text-xs text-zinc-400",
        FilterRow = "border-b border-zinc-200 dark:border-zinc-800",
        FilterCell = "px-2 py-1.5",
        FilterInput = "h-8 w-full min-w-20 rounded-md border border-zinc-300 bg-white px-2 text-sm font-normal focus:border-blue-500 focus:outline-hidden focus:ring-2 focus:ring-blue-500/30 dark:border-zinc-700 dark:bg-zinc-950",
        Body = "[&>tr:last-child]:border-0",
        Row = "border-b border-zinc-200 transition-colors hover:bg-zinc-50 data-[selected]:bg-blue-50 dark:border-zinc-800 dark:hover:bg-zinc-900/60 dark:data-[selected]:bg-blue-950/40",
        Cell = "px-3 py-2 align-middle data-[align=end]:text-right data-[align=center]:text-center",
        EditableCell = "cursor-text hover:bg-blue-50/70 focus:outline-2 focus:-outline-offset-2 focus:outline-blue-500 data-[state=pending]:opacity-60 data-[invalid]:bg-red-50 dark:hover:bg-blue-950/30 dark:data-[invalid]:bg-red-950/40",
        Editor = "h-8 w-full min-w-24 rounded-md border border-blue-500 bg-white px-2 text-sm shadow-sm focus:outline-hidden focus:ring-2 focus:ring-blue-500/30 aria-invalid:border-red-500 dark:bg-zinc-950",
        EditorError = "mt-1 text-xs font-medium text-red-600 dark:text-red-400",
        SelectCell = "w-10 px-3",
        Checkbox = "size-4 rounded border-zinc-300 accent-blue-600",
        ActionsCell = "px-3 py-1 text-right whitespace-nowrap",
        ActionButton = "data-[variant=danger]:text-red-600 aria-disabled:pointer-events-none aria-disabled:opacity-50 dark:data-[variant=danger]:text-red-400 cursor-pointer",
        Empty = "px-3 py-10 text-center text-zinc-500 dark:text-zinc-400",
        LoadError = "rounded-md border border-red-200 bg-red-50 p-4 text-sm text-red-800 dark:border-red-900 dark:bg-red-950 dark:text-red-200",
        Footer = "flex flex-wrap items-center justify-between gap-2",
        ResizeHandle = "after:absolute after:inset-y-2 after:end-0.5 after:w-0.5 after:rounded after:bg-zinc-200 hover:after:bg-blue-500 focus-visible:after:bg-blue-500 dark:after:bg-zinc-700",
        ColumnPicker = "min-w-48 rounded-md border border-zinc-200 bg-white p-1 text-sm shadow-lg dark:border-zinc-800 dark:bg-zinc-900",
        ColumnPickerItem = "flex items-center gap-2 rounded px-2 py-1.5 hover:bg-zinc-100 dark:hover:bg-zinc-800 cursor-pointer",
        SaveButton = "mt-2",
        EmptyRow = "hover:bg-transparent",
        NoMatchesRow = "hover:bg-transparent",
        Pagination = "ms-auto",
    };

    internal static readonly GridClasses Shadcn = new()
    {
        Root = "grid gap-3",
        Toolbar = "flex flex-wrap items-center gap-2",
        ToolbarButton = "",
        Summary = "ml-auto text-sm text-muted-foreground",
        TableWrapper = "relative w-full overflow-x-auto rounded-md border",
        Table = "w-full caption-bottom text-sm",
        Caption = "mt-4 text-sm text-muted-foreground",
        Head = "[&_tr]:border-b",
        HeaderRow = "border-b transition-colors hover:bg-muted/50",
        HeaderCell = "h-10 px-2 text-left align-middle font-medium whitespace-nowrap text-foreground data-[align=end]:text-right data-[align=center]:text-center",
        SortButton = "-ml-2 inline-flex h-8 items-center gap-1 rounded-md px-2 hover:bg-accent hover:text-accent-foreground cursor-pointer",
        SortIcon = "text-xs text-muted-foreground",
        FilterRow = "border-b",
        FilterCell = "px-2 py-1.5",
        FilterInput = "flex h-8 w-full min-w-20 rounded-md border border-input bg-transparent px-2 text-sm font-normal shadow-xs focus-visible:outline-hidden focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 dark:bg-input/30",
        Body = "[&_tr:last-child]:border-0",
        Row = "border-b transition-colors hover:bg-muted/50 data-[selected]:bg-muted",
        Cell = "p-2 align-middle whitespace-nowrap data-[align=end]:text-right data-[align=center]:text-center",
        EditableCell = "cursor-text rounded-sm focus:outline-hidden focus:ring-2 focus:ring-inset focus:ring-ring/50 data-[state=pending]:opacity-60 data-[invalid]:bg-destructive/10",
        Editor = "flex h-8 w-full min-w-24 rounded-md border border-ring bg-background px-2 text-sm shadow-xs focus-visible:outline-hidden ring-[3px] ring-ring/50 aria-invalid:border-destructive aria-invalid:ring-destructive/20",
        EditorError = "mt-1 text-xs text-destructive",
        SelectCell = "w-10 p-2",
        Checkbox = "size-4 shrink-0 rounded-[4px] border border-input shadow-xs accent-primary",
        ActionsCell = "p-2 text-right whitespace-nowrap",
        ActionButton = "data-[variant=danger]:text-destructive aria-disabled:pointer-events-none aria-disabled:opacity-50",
        Empty = "h-24 text-center text-muted-foreground",
        LoadError = "rounded-lg border border-destructive/50 px-4 py-3 text-sm text-destructive",
        Footer = "flex flex-wrap items-center justify-between gap-2",
        ResizeHandle = "after:absolute after:inset-y-2 after:end-0.5 after:w-0.5 after:rounded after:bg-border hover:after:bg-ring focus-visible:after:bg-ring",
        ColumnPicker = "min-w-[8rem] overflow-hidden rounded-md border bg-popover p-1 text-popover-foreground shadow-md",
        ColumnPickerItem = "flex cursor-default items-center gap-2 rounded-sm px-2 py-1.5 text-sm select-none hover:bg-accent hover:text-accent-foreground",
        SaveButton = "mt-2",
        EmptyRow = "hover:bg-transparent",
        NoMatchesRow = "hover:bg-transparent",
        Pagination = "ms-auto",
    };
}

public partial record EmblazorTheme
{
    public GridClasses Grid { get; init; } = new();
}
