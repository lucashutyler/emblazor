namespace Emblazor;

/// <summary>
/// Every piece of text Emblazor renders on its own. Replace values to localize:
/// <c>options.Strings = new() { NoItems = "Keine Einträge" }</c>, or set <see cref="EmblazorOptions.StringsFor"/>
/// for an app in more than one language. Strings containing <c>{0}</c> are composite format strings.
/// A count has a string for exactly one and a string for every other number, so a language with more plural forms
/// words the second one to suit any number, as in "Rows: {0}".
/// </summary>
public sealed record EmblazorStrings
{
    public string Yes { get; init; } = "Yes";
    public string No { get; init; } = "No";
    public string Close { get; init; } = "Close";
    public string Cancel { get; init; } = "Cancel";
    public string Confirm { get; init; } = "Confirm";
    public string Save { get; init; } = "Save";
    public string Loading { get; init; } = "Loading…";
    public string Required { get; init; } = "Required";
    public string Dismiss { get; init; } = "Dismiss";
    public string Notifications { get; init; } = "Notifications";
    public string NetworkError { get; init; } = "The server couldn't be reached. Your change wasn't saved.";
    public string ServerError { get; init; } = "Something went wrong on the server. Your change wasn't saved.";
    public string InvalidValue { get; init; } = "Enter a valid value.";
    public string MinimumValue { get; init; } = "Enter {0} or more.";
    public string MaximumValue { get; init; } = "Enter {0} or less.";
    public string StepValue { get; init; } = "Enter a value in steps of {0}.";
    public string EarliestValue { get; init; } = "Enter {0} or later.";
    public string LatestValue { get; init; } = "Enter {0} or earlier.";
    public string ValueBetween { get; init; } = "Enter a value from {0} to {1}.";
    public string StaticPreviewNotSaved { get; init; } = "This is a static preview with no server, so changes aren't saved. They last until you reload the page.";
    public string StaticPreviewNeedsServer { get; init; } = "This needs a server, and this static preview doesn't have one.";

    public string NoItems { get; init; } = "No items to display.";
    public string NoMatches { get; init; } = "No rows match the filters.";
    public string ApplyFilters { get; init; } = "Apply filters";
    public string SaveSelection { get; init; } = "Save selection";
    public string RowCount { get; init; } = "{0} rows";

    /// <summary>The grid's summary when there is exactly one row. See <see cref="RowCount"/>.</summary>
    public string OneRow { get; init; } = "1 row";

    public string RowRange { get; init; } = "{0}–{1} of {2} rows";
    public string LoadError { get; init; } = "The data couldn't be loaded.";
    public string FilterBy { get; init; } = "Filter {0}";
    public string SelectAllRows { get; init; } = "Select all rows";
    public string SelectRow { get; init; } = "Select row";
    public string RowActions { get; init; } = "Actions";
    public string Columns { get; init; } = "Columns";
    public string ExportCsv { get; init; } = "Export CSV";
    public string EditCell { get; init; } = "Edit {0}";
    public string ResizeColumn { get; init; } = "Resize {0}";
    public string ResetColumns { get; init; } = "Reset columns";
    public string TooManyRows { get; init; } = "There are more than {0:N0} rows. Filter the grid to fewer, then try again.";
    public string RowsShown { get; init; } = "{0} of {1} rows";

    /// <summary><see cref="RowsShown"/> when the grid has exactly one row.</summary>
    public string OneRowShown { get; init; } = "{0} of 1 row";

    public string Pagination { get; init; } = "Pagination";
    public string PaginationOf { get; init; } = "{0} pagination";
    public string PreviousPage { get; init; } = "Previous";
    public string NextPage { get; init; } = "Next";
    public string FirstPage { get; init; } = "First";
    public string LastPage { get; init; } = "Last";
    public string PageNumber { get; init; } = "Page {0}";

    public string Breadcrumbs { get; init; } = "Breadcrumb";
    public string OpenNavigation { get; init; } = "Open navigation";
    public string NoOptions { get; init; } = "No matches";
    public string Searching { get; init; } = "Searching…";
    public string ChooseFile { get; init; } = "Choose files";
    public string DropFiles { get; init; } = "or drop them here";
    public string ChooseOneFile { get; init; } = "Choose a file";
    public string DropOneFile { get; init; } = "or drop it here";
    public string Uploading { get; init; } = "Uploading…";
    public string FileTooLarge { get; init; } = "{0} is larger than {1}.";
    public string StepOf { get; init; } = "Step {0} of {1}";
    public string Back { get; init; } = "Back";
    public string Next { get; init; } = "Next";
    public string Finish { get; init; } = "Finish";

    public string Remove { get; init; } = "Remove";

    public string SkipToContent { get; init; } = "Skip to main content";
    public string Navigation { get; init; } = "Navigation";
    public string CloseNavigation { get; init; } = "Close navigation";

    /// <summary>A server search without JavaScript got text that isn't exactly one option's.</summary>
    public string TypeAnOption { get; init; } = "Type the full name of one option.";

    public string SearchFailed { get; init; } = "The search couldn't be completed.";
    public string TooManyFiles { get; init; } = "Too many files. The limit is {0}.";
    public string FileTypeNotAllowed { get; init; } = "{0} isn't an accepted file type.";
    public string RemoveFile { get; init; } = "Remove {0}";
    public string Upload { get; init; } = "Upload";

    public string FileAdded { get; init; } = "{0} added";

    public string FileRemoved { get; init; } = "{0} removed";

    public string ShowChildren { get; init; } = "Show contents";
    public string StepCompleted { get; init; } = "completed";
    public string ChartCategory { get; init; } = "Category";

    /// <summary>Announced to screen readers when a change has been saved.</summary>
    public string Saved { get; init; } = "Saved";

    /// <summary>Announced when an autocomplete shows one option.</summary>
    public string OneResult { get; init; } = "1 result";

    public string ResultCount { get; init; } = "{0} results";

    public string Uploaded { get; init; } = "Upload complete";

    public string RowRemoved { get; init; } = "Row removed";

    /// <summary>Announced when a tree node's children have arrived.</summary>
    public string ItemsLoaded { get; init; } = "{0} items loaded";

    /// <summary><see cref="ItemsLoaded"/> for exactly one.</summary>
    public string OneItemLoaded { get; init; } = "1 item loaded";

    /// <summary>A file size in bytes. The sizes below divide by 1024.</summary>
    public string Bytes { get; init; } = "{0} B";
    public string Kilobytes { get; init; } = "{0} KB";
    public string Megabytes { get; init; } = "{0} MB";
    public string Gigabytes { get; init; } = "{0} GB";
    public string Terabytes { get; init; } = "{0} TB";

    /// <summary>A chart's axis labels in thousands, unless the chart has its own format.</summary>
    public string Thousands { get; init; } = "{0}K";
    public string Millions { get; init; } = "{0}M";
    public string Billions { get; init; } = "{0}B";

    /// <summary>Shown when a value is shorter than its field allows. {0} is the minimum length.</summary>
    public string TooShort { get; init; } = "Enter at least {0} characters.";
    public string TooLong { get; init; } = "Enter no more than {0} characters.";

    public string ControlDisabled { get; init; } = "This control is disabled.";
    public string FieldReadOnly { get; init; } = "This field is read-only.";
    public string UnknownMenuItem { get; init; } = "Unknown menu item.";
    public string UnknownAction { get; init; } = "Unknown action.";
    public string EditsNotAccepted { get; init; } = "This grid doesn't accept edits.";
    public string NoEditableValues { get; init; } = "No editable values were posted.";
    public string InvalidRowKey { get; init; } = "The row key isn't valid.";
    public string RowActionUnavailable { get; init; } = "That action isn't available for this row.";
    public string InvalidNodeKey { get; init; } = "The node key isn't valid.";
    public string SelectionNotAccepted { get; init; } = "Selection can't be saved here.";
    public string InvalidSelection { get; init; } = "The selection isn't valid.";
    public string SingleSelectionOnly { get; init; } = "Only one item can be selected.";
    public string DocumentChanged { get; init; } = "This page shows another document now. Reload it.";
    public string DocumentReadOnly { get; init; } = "This document is read-only.";
    public string RequestRejected { get; init; } = "The server rejected the request.";
    public string ActionNotHandled { get; init; } = "No Emblazor component on this page handled the action.";
    public string AntiforgeryFailed { get; init; } = "The request failed antiforgery validation. Reload the page and try again.";
    public string UnreadableRequest { get; init; } = "The request was too large for the server, or couldn't be read, so nothing was saved.";
    public string UnknownForm { get; init; } = "No form named '{0}' is on this page, so nothing handled the action. Reload the page and try again.";

    /// <summary>The text of the spreadsheet, the document editor and the presentation.</summary>
    public EditorStrings Editors { get; init; } = new();
}
