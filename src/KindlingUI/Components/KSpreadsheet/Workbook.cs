using System.Text.Json;
using System.Text.RegularExpressions;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// A workbook held in one value, for sheets small enough to load whole. Store <see cref="ToArray"/> and, when several
/// people can save at once, <see cref="Revision"/> in a column of its own used as a concurrency token.
/// </summary>
public sealed partial class Workbook : IWorkbookStore
{
    internal const int MaxColumns = 1000;
    internal const int MaxSheets = 200;
    private const string FormatName = "kindling-workbook";
    private const int FormatVersion = 1;

    private readonly Dictionary<string, SheetRows> _rows = new(StringComparer.Ordinal);
    private List<WorkbookLogEntry> _log = [];
    private string? _syncState;

    public long Revision { get; private set; }

    public IReadOnlyList<SheetInfo> Sheets { get; private set; } = [];

    /// <summary>Reads what <see cref="ToArray"/> wrote.</summary>
    public static Workbook Load(ReadOnlySpan<byte> content)
    {
        StoredWorkbook stored;
        try
        {
            stored = JsonSerializer.Deserialize<StoredWorkbook>(content, DocumentJson.Options) ?? throw new DocumentFormatException("The workbook is empty.");
        }
        catch (JsonException ex)
        {
            throw new DocumentFormatException("This isn't a KindlingUI workbook.", ex);
        }

        if (stored.Format != FormatName || stored.Version != FormatVersion)
        {
            throw new DocumentFormatException("This isn't a KindlingUI workbook, or it was written by a newer version.");
        }

        var workbook = new Workbook { Revision = stored.Revision, _syncState = stored.Sync, _log = stored.Log?.ToList() ?? [] };
        foreach (var sheet in stored.Sheets)
        {
            workbook._rows.Add(sheet.Id, new SheetRows(sheet.Rows));
        }

        workbook.Sheets = stored.Sheets.Select(s => new SheetInfo
        {
            Id = s.Id,
            Name = s.Name,
            RowCount = s.Rows.Count,
            Columns = s.Columns,
            FrozenRows = s.FrozenRows,
            FrozenColumns = s.FrozenColumns,
        }).ToList();
        return workbook;
    }

    public byte[] ToArray() => JsonSerializer.SerializeToUtf8Bytes(
        new StoredWorkbook
        {
            Format = FormatName,
            Version = FormatVersion,
            Revision = Revision,
            Sync = _syncState,
            Log = _log.Count == 0 ? null : _log,
            Sheets = Sheets.Select(s => new StoredSheet
            {
                Id = s.Id,
                Name = s.Name,
                Columns = s.Columns,
                FrozenRows = s.FrozenRows,
                FrozenColumns = s.FrozenColumns,
                Rows = _rows[s.Id].Rows,
            }).ToList(),
        },
        DocumentJson.Options);

    /// <summary>
    /// Adds a sheet, with its values by row. Text starting with <c>=</c> is a formula in the usual notation, such as
    /// <c>=SUM(B2:B9)</c> or <c>=Budget!F6*2</c>, where the other sheet has been added before. It has no result until a
    /// browser calculates it.
    /// </summary>
    public SheetInfo AddSheet(string name, IEnumerable<IReadOnlyList<object?>> rows, int columns = 26)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (!IsSheetName(name))
        {
            throw new ArgumentException($"'{name}' isn't a valid sheet name.", nameof(name));
        }

        var values = rows.ToList();
        var columnCount = Math.Max(columns, values.Count == 0 ? 1 : values.Max(r => r.Count));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(columnCount, MaxColumns, nameof(columns));
        var id = Enumerable.Range(1, int.MaxValue).Select(i => $"s{i}").First(i => !_rows.ContainsKey(i));
        var ids = Enumerable.Range(1, columnCount).Select(i => $"c{i}").ToList();
        var sheetRows = values.Select((row, position) => new SheetRow
        {
            Id = $"r{position + 1}",
            Position = position,
            Cells = row.Select((value, column) => (Column: ids[column], Cell: ToCell(value, columnCount, values.Count)))
                .Where(c => !c.Cell.IsEmpty)
                .ToDictionary(c => c.Column, c => c.Cell, StringComparer.Ordinal),
        }).ToList();

        var sheet = new SheetInfo
        {
            Id = id,
            Name = UniqueSheetName(name, Sheets.Select(s => s.Name)),
            RowCount = sheetRows.Count,
            Columns = ids.Select(c => new SheetColumn(c)).ToList(),
        };
        _rows.Add(id, new SheetRows(sheetRows));
        Sheets = [.. Sheets, sheet];
        return sheet;
    }

    /// <summary>A sheet's rows in order.</summary>
    public IReadOnlyList<SheetRow> RowsOf(string sheetId) => _rows[sheetId].Rows;

    ValueTask<WorkbookHeader> IWorkbookStore.GetHeaderAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(new WorkbookHeader { Revision = Revision, Sheets = Sheets, SyncState = _syncState });

    ValueTask<IReadOnlyList<SheetRow>> IWorkbookStore.ReadRangeAsync(string sheetId, long top, int count, CancellationToken cancellationToken)
    {
        var rows = _rows[sheetId].Rows;
        var start = (int)Math.Min(top, rows.Count);
        return ValueTask.FromResult<IReadOnlyList<SheetRow>>(rows.GetRange(start, Math.Min(count, rows.Count - start)));
    }

    ValueTask<IReadOnlyList<SheetRow>> IWorkbookStore.GetRowsAsync(string sheetId, IReadOnlyCollection<string> rowIds, CancellationToken cancellationToken)
    {
        var rows = _rows[sheetId];
        return ValueTask.FromResult<IReadOnlyList<SheetRow>>(rowIds.Select(rows.Find).OfType<SheetRow>().ToList());
    }

    ValueTask<IReadOnlyList<WorkbookLogEntry>> IWorkbookStore.ReadLogAsync(long revision, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<WorkbookLogEntry>>(_log.Where(e => e.Revision > revision).ToList());

    ValueTask<SheetAggregate?> IWorkbookStore.AggregateAsync(SheetRangeQuery range, CancellationToken cancellationToken)
    {
        var rows = _rows[range.SheetId];
        if (rows.Find(range.FirstRowId) is not { } first || rows.Find(range.LastRowId) is not { } last)
        {
            return ValueTask.FromResult<SheetAggregate?>(null);
        }

        var (top, bottom) = (Math.Min(first.Position, last.Position), Math.Max(first.Position, last.Position));
        var (sum, count, min, max) = (0d, 0L, double.MaxValue, double.MinValue);
        foreach (var cell in rows.Rows.Skip((int)top).Take((int)(bottom - top + 1)).SelectMany(r => range.ColumnIds.Select(c => r.Cells.GetValueOrDefault(c))))
        {
            if (cell?.Formula is not null)
            {
                return ValueTask.FromResult<SheetAggregate?>(null);
            }

            if (cell?.Value is double value)
            {
                (sum, count, min, max) = (sum + value, count + 1, Math.Min(min, value), Math.Max(max, value));
            }
        }

        return ValueTask.FromResult<SheetAggregate?>(count == 0 ? new SheetAggregate(0, 0, null, null) : new SheetAggregate(sum, count, min, max));
    }

    ValueTask IWorkbookStore.CommitAsync(WorkbookCommit commit, CancellationToken cancellationToken)
    {
        if (commit.ExpectedRevision != Revision)
        {
            throw new InvalidOperationException("The workbook has changed since the change set was worked out.");
        }

        foreach (var id in commit.DeletedSheets)
        {
            _rows.Remove(id);
        }

        foreach (var sheet in commit.Header.Sheets)
        {
            _rows.TryAdd(sheet.Id, new SheetRows([]));
        }

        foreach (var change in commit.Structure)
        {
            _rows[change.SheetId].Apply(change);
        }

        foreach (var (sheetId, rows) in commit.Rows)
        {
            _rows[sheetId].Replace(rows);
        }

        foreach (var sheet in commit.Header.Sheets)
        {
            var before = Sheets.FirstOrDefault(s => s.Id == sheet.Id);
            if (before is not null && before.Columns.Any(c => !sheet.Columns.Any(kept => kept.Id == c.Id)))
            {
                _rows[sheet.Id].KeepColumns(sheet.Columns.Select(c => c.Id).ToHashSet(StringComparer.Ordinal));
            }
        }

        Revision = commit.Header.Revision;
        Sheets = commit.Header.Sheets;
        _syncState = commit.Header.SyncState;
        _log.RemoveAll(e => e.Revision <= commit.TrimLogThrough);
        if (commit.LogEntry is not null)
        {
            _log.Add(commit.LogEntry);
        }

        return ValueTask.CompletedTask;
    }

    internal static string CellTarget(string sheet, string row, string column) => $"{sheet}/{row}/{column}";

    internal static bool IsSheetName(string name) => name.Length is > 0 and <= 100 && !name.Any(char.IsControl) && name.Trim() == name;

    internal static string UniqueSheetName(string name, IEnumerable<string> taken)
    {
        var names = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Enumerable.Range(1, int.MaxValue).Select(i => i == 1 ? name : $"{name} ({i})").First(candidate => !names.Contains(candidate));
    }

    private SheetCell ToCell(object? value, int columns, int rows) =>
        value is string text && text.StartsWith('=') ? new SheetCell { Formula = ToStoredFormula(text, columns, rows) } : new SheetCell { Value = value };

    private string ToStoredFormula(string formula, int columns, int rows) => Reference().Replace(formula, match =>
    {
        if (!match.Groups["column"].Success)
        {
            return match.Value;
        }

        var column = match.Groups["column"].Value.Aggregate(0, (number, letter) => (number * 26) + char.ToUpperInvariant(letter) - 'A' + 1) - 1;
        var row = int.Parse(match.Groups["row"].Value, System.Globalization.CultureInfo.InvariantCulture) - 1;
        var (prefix, columnId, rowId) = ("", column < columns ? $"c{column + 1}" : null, row >= 0 && row < rows ? $"r{row + 1}" : null);
        if (match.Groups["sheet"] is { Success: true, Value: var quoted })
        {
            var name = quoted.StartsWith('\'') ? quoted[1..^1].Replace("\'\'", "\'", StringComparison.Ordinal) : quoted;
            var other = Sheets.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"'{formula}' refers to the sheet '{name}', which hasn't been added yet.", nameof(formula));
            (prefix, columnId, rowId) = ($"{other.Id}!", other.Columns.ElementAtOrDefault(column)?.Id, _rows[other.Id].Rows.ElementAtOrDefault(row)?.Id);
        }

        return columnId is not null && rowId is not null
            ? $"{{{prefix}{match.Groups["fixedColumn"].Value}{columnId}.{match.Groups["fixedRow"].Value}{rowId}}}"
            : throw new ArgumentException($"'{match.Value}' in '{formula}' is outside the sheet.", nameof(formula));
    });

    // Text in quotes matches first, so what looks like a reference inside it is left alone.
    [GeneratedRegex("""
        "(?:[^"]|"")*"|(?<![\w.$'])(?:(?<sheet>'(?:[^']|'')+'|[\p{L}_][\w.]*)!)?(?<fixedColumn>\$?)(?<column>[A-Za-z]{1,3})(?<fixedRow>\$?)(?<row>[0-9]{1,7})(?![\w(.])
        """)]
    private static partial Regex Reference();

    private sealed class SheetRows(List<SheetRow> rows)
    {
        private Dictionary<string, int>? _index;

        public List<SheetRow> Rows { get; } = rows.Select((row, i) => row.Position == i ? row : row with { Position = i }).ToList();

        private Dictionary<string, int> Index => _index ??= Rows.Select((row, i) => (row.Id, i)).ToDictionary(r => r.Id, r => r.i, StringComparer.Ordinal);

        public SheetRow? Find(string id) => Index.TryGetValue(id, out var i) ? Rows[i] : null;

        public void Apply(RowStructureChange change)
        {
            if (change.DeletedRowIds.Count > 0)
            {
                var deleted = change.DeletedRowIds.ToHashSet(StringComparer.Ordinal);
                Rows.RemoveAll(r => deleted.Contains(r.Id));
            }

            Rows.InsertRange((int)change.Position, change.InsertedRowIds.Select(id => new SheetRow { Id = id, Cells = new Dictionary<string, SheetCell>() }));
            for (var i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Position != i)
                {
                    Rows[i] = Rows[i] with { Position = i };
                }
            }

            _index = null;
        }

        public void Replace(IReadOnlyList<SheetRow> changed)
        {
            foreach (var row in changed)
            {
                var i = Index[row.Id];
                Rows[i] = row with { Position = i };
            }
        }

        public void KeepColumns(HashSet<string> columns)
        {
            for (var i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Cells.Keys.Any(c => !columns.Contains(c)))
                {
                    Rows[i] = Rows[i] with { Cells = Rows[i].Cells.Where(c => columns.Contains(c.Key)).ToDictionary(StringComparer.Ordinal) };
                }
            }
        }
    }

    private sealed record StoredWorkbook
    {
        public required string Format { get; init; }

        public required int Version { get; init; }

        public long Revision { get; init; }

        public string? Sync { get; init; }

        public IReadOnlyList<WorkbookLogEntry>? Log { get; init; }

        public required IReadOnlyList<StoredSheet> Sheets { get; init; }
    }

    private sealed record StoredSheet
    {
        public required string Id { get; init; }

        public required string Name { get; init; }

        public required IReadOnlyList<SheetColumn> Columns { get; init; }

        public int FrozenRows { get; init; }

        public int FrozenColumns { get; init; }

        public required List<SheetRow> Rows { get; init; }
    }
}
