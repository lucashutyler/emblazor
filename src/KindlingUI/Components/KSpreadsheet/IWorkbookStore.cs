namespace KindlingUI;

/// <summary>
/// Where a <see cref="KSpreadsheet"/> reads a sheet from and writes changes to. <see cref="Workbook"/> implements it
/// over one value for small sheets. Implement it over your database for sheets too large to load whole: reads are by
/// range or by row id, and every change set arrives as one <see cref="WorkbookCommit"/> to write in one transaction.
/// </summary>
public interface IWorkbookStore
{
    ValueTask<WorkbookHeader> GetHeaderAsync(CancellationToken cancellationToken = default);

    /// <summary>Up to <paramref name="count"/> rows in order, starting at the zero-based position <paramref name="top"/>.</summary>
    ValueTask<IReadOnlyList<SheetRow>> ReadRangeAsync(string sheetId, long top, int count, CancellationToken cancellationToken = default);

    /// <summary>The rows with these ids, in any order, with their current positions. Ids that don't exist are left out.</summary>
    ValueTask<IReadOnlyList<SheetRow>> GetRowsAsync(string sheetId, IReadOnlyCollection<string> rowIds, CancellationToken cancellationToken = default);

    /// <summary>The log entries after <paramref name="revision"/>, oldest first.</summary>
    ValueTask<IReadOnlyList<WorkbookLogEntry>> ReadLogAsync(long revision, CancellationToken cancellationToken = default);

    /// <summary>
    /// Totals over a range too large to send to a browser, or null when the range has a formula in it (its stored
    /// results may be out of date) or the store can't tell.
    /// </summary>
    ValueTask<SheetAggregate?> AggregateAsync(SheetRangeQuery range, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes one change set, all or nothing. Throw when the stored revision isn't
    /// <see cref="WorkbookCommit.ExpectedRevision"/>: the browser tries again and the change is applied to what's there then.
    /// </summary>
    ValueTask CommitAsync(WorkbookCommit commit, CancellationToken cancellationToken = default);
}

/// <summary>Everything about a workbook but its rows.</summary>
public sealed record WorkbookHeader
{
    /// <summary>Goes up by one with every change set.</summary>
    public long Revision { get; init; }

    public required IReadOnlyList<SheetInfo> Sheets { get; init; }

    /// <summary>The library's own bookkeeping. Store it with the workbook and give it back unchanged.</summary>
    public string? SyncState { get; init; }
}

public sealed record SheetInfo
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public long RowCount { get; init; }

    public required IReadOnlyList<SheetColumn> Columns { get; init; }

    public int FrozenRows { get; init; }

    public int FrozenColumns { get; init; }
}

public sealed record SheetColumn(string Id, int? Width = null);

/// <summary>A row, with its cells by column id.</summary>
public sealed record SheetRow
{
    public required string Id { get; init; }

    /// <summary>The zero-based position in the sheet. Set on reads; in a commit, <see cref="WorkbookCommit.Structure"/> decides it.</summary>
    public long Position { get; init; }

    /// <summary>The revision that last changed the row, and the tab that did. Store both.</summary>
    public long Revision { get; init; }

    public string? ChangedBy { get; init; }

    public int? Height { get; init; }

    public required IReadOnlyDictionary<string, SheetCell> Cells { get; init; }
}

/// <summary>One applied change set, for other tabs to catch up with.</summary>
public sealed record WorkbookLogEntry(long Revision, string Client, string Content);

/// <summary>A block of cells, from one row to another and one column to another, both included.</summary>
public sealed record SheetRangeQuery(string SheetId, string FirstRowId, string LastRowId, IReadOnlyList<string> ColumnIds);

public sealed record SheetAggregate(double Sum, long Count, double? Min, double? Max);

/// <summary>One change set, worked out and ready to be written in one transaction.</summary>
public sealed record WorkbookCommit
{
    public required long ExpectedRevision { get; init; }

    /// <summary>Replaces the stored header.</summary>
    public required WorkbookHeader Header { get; init; }

    /// <summary>Rows inserted and deleted, to apply in this order, after <see cref="DeletedSheets"/> and before <see cref="Rows"/>.</summary>
    public required IReadOnlyList<RowStructureChange> Structure { get; init; }

    /// <summary>The full new content of every changed row that isn't deleted, by sheet id.</summary>
    public required IReadOnlyDictionary<string, IReadOnlyList<SheetRow>> Rows { get; init; }

    /// <summary>Sheets whose rows to delete, before anything else. The same id can come back as a new, empty sheet.</summary>
    public required IReadOnlyList<string> DeletedSheets { get; init; }

    /// <summary>An entry to add to the log, or null when the change set only checked something out or in.</summary>
    public WorkbookLogEntry? LogEntry { get; init; }

    /// <summary>Log entries up to and including this revision can be deleted.</summary>
    public long TrimLogThrough { get; init; }
}

/// <summary>Rows to insert starting at <paramref name="Position"/>, or to delete wherever they are.</summary>
public sealed record RowStructureChange(string SheetId, long Position, IReadOnlyList<string> InsertedRowIds, IReadOnlyList<string> DeletedRowIds);
