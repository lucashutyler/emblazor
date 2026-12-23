namespace Emblazor;

/// <summary>
/// Every piece of text Emblazor renders on its own. Replace values to localize:
/// <c>options.Strings = new() { NoItems = "Keine Einträge" }</c>.
/// Strings containing <c>{0}</c> are composite format strings.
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
    public string RowRange { get; init; } = "{0}–{1} of {2} rows";
    public string LoadError { get; init; } = "The data couldn't be loaded.";
    public string SortBy { get; init; } = "Sort by {0}";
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

    public string Pagination { get; init; } = "Pagination";
    public string PaginationOf { get; init; } = "{0} pagination";
    public string PreviousPage { get; init; } = "Previous";
    public string NextPage { get; init; } = "Next";
    public string FirstPage { get; init; } = "First";
    public string LastPage { get; init; } = "Last";
    public string PageNumber { get; init; } = "Page {0}";
    public string PageSummary { get; init; } = "Page {0} of {1}";

    public string Breadcrumbs { get; init; } = "Breadcrumb";
    public string OpenNavigation { get; init; } = "Open navigation";
    public string NoOptions { get; init; } = "No matches";
    public string Searching { get; init; } = "Searching…";
    public string ChooseFile { get; init; } = "Choose files";
    public string DropFiles { get; init; } = "or drop them here";
    public string Uploading { get; init; } = "Uploading…";
    public string FileTooLarge { get; init; } = "{0} is larger than {1}.";
    public string StepOf { get; init; } = "Step {0} of {1}";
    public string Back { get; init; } = "Back";
    public string Next { get; init; } = "Next";
    public string Finish { get; init; } = "Finish";
    public string ExpandAll { get; init; } = "Expand all";
    public string CollapseAll { get; init; } = "Collapse all";

    public string Remove { get; init; } = "Remove";

    public string SkipToContent { get; init; } = "Skip to main content";
    public string Navigation { get; init; } = "Navigation";
    public string CloseNavigation { get; init; } = "Close navigation";

    public string SearchFailed { get; init; } = "The search couldn't be completed.";
    public string TooManyFiles { get; init; } = "Too many files. The limit is {0}.";
    public string FileTypeNotAllowed { get; init; } = "{0} isn't an accepted file type.";
    public string RemoveFile { get; init; } = "Remove {0}";
    public string Upload { get; init; } = "Upload";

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

    /// <summary>The text of the spreadsheet, the document editor and the presentation.</summary>
    public EditorStrings Editors { get; init; } = new();
}
