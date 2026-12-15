using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>Applies a change set to the rows it names and collects what has to be written.</summary>
internal sealed class WorkbookChangeSession : ChangeSession<SheetOperation>
{
    private readonly List<Sheet> _sheets;
    private readonly List<RowStructureChange> _structure = [];
    private readonly List<string> _deletedSheets = [];

    public WorkbookChangeSession(ChangeRequest request, WorkbookHeader header, SyncState state, DateTimeOffset now, IReadOnlyDictionary<string, IReadOnlyList<SheetRow>> rows)
        : base(request, state, header.Revision, now) =>
        _sheets = header.Sheets.Select(s => new Sheet(s, rows.GetValueOrDefault(s.Id) ?? [])).ToList();

    /// <summary>The ids of every row the operations name, by sheet, so they can be read in one go.</summary>
    public static Dictionary<string, HashSet<string>> NamedRows(IReadOnlyList<SheetOperation> operations)
    {
        var named = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var operation in operations)
        {
            IEnumerable<string> rows = operation switch
            {
                SetCells cells => cells.Cells.Select(c => c.Row),
                SetResults results => results.Cells.Select(c => c.Row),
                FormatCells format => format.Cells.Select(c => c[0]),
                InsertRows { After: { } after } insert => insert.Rows.Append(after),
                InsertRows insert => insert.Rows,
                DeleteRows delete => delete.Rows,
                ResizeRow resize => [resize.Row],
                CheckOutCell checkOut => [checkOut.Row],
                _ => [],
            };
            if (!named.TryGetValue(operation.Sheet, out var ids))
            {
                named[operation.Sheet] = ids = new HashSet<string>(StringComparer.Ordinal);
            }

            ids.UnionWith(rows);
        }

        return named;
    }

    public WorkbookCommit ToCommit(WorkbookLogEntry? logEntry, long trimLogThrough) => new()
    {
        ExpectedRevision = NextRevision - 1,
        Header = new WorkbookHeader { Revision = NextRevision, Sheets = _sheets.Select(s => s.ToInfo()).ToList(), SyncState = State.ToJson() },
        Structure = _structure,
        Rows = _sheets.Where(s => s.Rows.Values.Any(r => r.Changed)).ToDictionary(s => s.Id, s => s.ChangedRows(), StringComparer.Ordinal),
        DeletedSheets = _deletedSheets,
        LogEntry = logEntry,
        TrimLogThrough = trimLogThrough,
    };

    protected override string? CheckWhole(SheetOperation operation, IReadOnlyList<SheetOperation> operations, int groupStart, int index)
    {
        var earlier = operations.Skip(groupStart).Take(index - groupStart).Where(o => o.Sheet == operation.Sheet).ToList();
        var sheet = Find(operation.Sheet);
        if (sheet is null && operation is not InsertSheet && !earlier.OfType<InsertSheet>().Any())
        {
            return DropReasons.Deleted;
        }

        var newRows = earlier.OfType<InsertRows>().SelectMany(o => o.Rows).ToHashSet(StringComparer.Ordinal);
        var newColumns = earlier.SelectMany(o => o is InsertColumns c ? c.Columns : o is InsertSheet s ? s.Columns : []).ToHashSet(StringComparer.Ordinal);

        string? Cell(string rowId, string columnId, bool content)
        {
            var row = sheet?.Rows.GetValueOrDefault(rowId);
            if ((row is null && !newRows.Contains(rowId)) || (sheet?.HasColumn(columnId) != true && !newColumns.Contains(columnId)))
            {
                return DropReasons.Deleted;
            }

            return row is null ? null : CellProblem(sheet!, row, columnId, content);
        }

        return operation switch
        {
            SetCells cells => cells.Cells.Select(c => Cell(c.Row, c.Column, content: true)).FirstOrDefault(why => why is not null),
            FormatCells format => format.Cells.Select(c => Cell(c[0], c[1], content: false)).FirstOrDefault(why => why is not null),
            CheckOutCell checkOut => Cell(checkOut.Row, checkOut.Column, content: true),
            DeleteRows delete when sheet is not null => delete.Rows.Select(id => sheet.Rows.TryGetValue(id, out var row) ? RowProblem(sheet, row) : null).FirstOrDefault(why => why is not null),
            DeleteColumns delete => delete.Columns.Select(id => ColumnProblem(operation.Sheet, id)).FirstOrDefault(why => why is not null),
            DeleteSheet => SheetProblem(operation.Sheet),
            _ => null,
        };
    }

    protected override void ApplyOne(SheetOperation operation, int index)
    {
        if (operation is InsertSheet insertSheet)
        {
            ApplyInsertSheet(insertSheet, index);
            return;
        }

        if (operation is CheckInCell checkIn)
        {
            CheckIn(checkIn.Target);
            return;
        }

        if (Find(operation.Sheet) is not { } sheet)
        {
            if (operation is not (SetResults or DeleteSheet))
            {
                Drop(index, DropReasons.Deleted);
            }

            return;
        }

        switch (operation)
        {
            case SetCells cells: ApplyCells(sheet, cells, index); break;
            case SetResults results: ApplyResults(sheet, results); break;
            case FormatCells format: ApplyFormat(sheet, format, index); break;
            case InsertRows insert: ApplyInsertRows(sheet, insert); break;
            case DeleteRows delete: ApplyDeleteRows(sheet, delete, index); break;
            case InsertColumns insert: ApplyInsertColumns(sheet, insert, index); break;
            case DeleteColumns delete: ApplyDeleteColumns(sheet, delete, index); break;
            case ResizeRow resize: ApplyResizeRow(sheet, resize, index); break;
            case ResizeColumn resize: ApplyResizeColumn(sheet, resize, index); break;
            case FreezePanes freeze:
                sheet.FrozenRows = freeze.Rows;
                sheet.FrozenColumns = freeze.Columns;
                Log(freeze);
                break;
            case RenameSheet rename: ApplyRename(sheet, rename, index); break;
            case DeleteSheet delete: ApplyDeleteSheet(sheet, delete, index); break;
            case CheckOutCell checkOut when sheet.Rows.ContainsKey(checkOut.Row) && sheet.HasColumn(checkOut.Column): CheckOut(checkOut.Target, index); break;
            default: Drop(index, DropReasons.Deleted); break;
        }
    }

    private void ApplyCells(Sheet sheet, SetCells operation, int index)
    {
        var kept = Keep(operation.Cells, index, cell => Problem(sheet, cell.Row, cell.Column, content: true));
        foreach (var edit in kept)
        {
            var row = sheet.Rows[edit.Row];
            var format = edit.Cell.Format ?? row.Cells.GetValueOrDefault(edit.Column)?.Format;
            row.Set(edit.Column, edit.Cell with { Format = format?.OrNullIfEmpty() });
            Touch(row);
        }

        if (kept.Count > 0)
        {
            Log(operation with { Cells = kept });
        }
    }

    private void ApplyResults(Sheet sheet, SetResults operation)
    {
        var kept = operation.Cells.Where(edit =>
            sheet.Rows.TryGetValue(edit.Row, out var row)
            && row.Cells.GetValueOrDefault(edit.Column)?.Formula == edit.Cell.Formula
            && State.HeldByOther(Workbook.CellTarget(sheet.Id, edit.Row, edit.Column), Request.Client) is null).ToList();
        foreach (var edit in kept)
        {
            var row = sheet.Rows[edit.Row];
            row.Set(edit.Column, row.Cells[edit.Column] with { Value = edit.Cell.Value, Error = edit.Cell.Error });

            // Not a change anyone made, so it doesn't count against a guarded edit of the same row.
            row.Changed = true;
        }

        if (kept.Count > 0)
        {
            Log(operation with { Cells = kept });
        }
    }

    private void ApplyFormat(Sheet sheet, FormatCells operation, int index)
    {
        var kept = Keep(operation.Cells, index, cell => Problem(sheet, cell[0], cell[1], content: false));
        foreach (var cell in kept)
        {
            var row = sheet.Rows[cell[0]];
            row.Set(cell[1], (row.Cells.GetValueOrDefault(cell[1]) ?? new SheetCell()) with { Format = operation.Format?.OrNullIfEmpty() });
            Touch(row);
        }

        if (kept.Count > 0)
        {
            Log(operation with { Cells = kept });
        }
    }

    private void ApplyInsertRows(Sheet sheet, InsertRows operation)
    {
        var added = operation.Rows.Where(id => !sheet.Rows.ContainsKey(id)).ToList();
        if (added.Count == 0)
        {
            return;
        }

        var position = operation.After is null ? 0
            : sheet.Rows.TryGetValue(operation.After, out var anchor) ? anchor.Position + 1
            : Math.Min(operation.At, sheet.RowCount);
        foreach (var row in sheet.Rows.Values.Where(r => r.Position >= position))
        {
            row.Position += added.Count;
        }

        for (var i = 0; i < added.Count; i++)
        {
            var row = new Row(new SheetRow { Id = added[i], Position = position + i, Cells = new Dictionary<string, SheetCell>() });
            sheet.Rows.Add(row.Id, row);
            Touch(row);
        }

        sheet.RowCount += added.Count;
        _structure.Add(new RowStructureChange(sheet.Id, position, added, []));
        Log(operation with { Rows = added, At = position });
    }

    private void ApplyDeleteRows(Sheet sheet, DeleteRows operation, int index)
    {
        var kept = Keep(operation.Rows, index, id => sheet.Rows.TryGetValue(id, out var row) ? RowProblem(sheet, row) : null)
            .Where(sheet.Rows.ContainsKey).ToList();
        if (kept.Count == 0)
        {
            return;
        }

        var positions = kept.Select(id => sheet.Rows[id].Position).ToList();
        foreach (var id in kept)
        {
            sheet.Rows.Remove(id);
            ForgetCheckOuts(target => target.StartsWith($"{sheet.Id}/{id}/", StringComparison.Ordinal));
        }

        var sorted = positions.Order().ToList();
        foreach (var row in sheet.Rows.Values)
        {
            row.Position -= ~sorted.BinarySearch(row.Position);
        }

        sheet.RowCount -= kept.Count;
        _structure.Add(new RowStructureChange(sheet.Id, 0, [], kept));
        Log(operation with { Rows = kept, At = positions });
    }

    private void ApplyInsertColumns(Sheet sheet, InsertColumns operation, int index)
    {
        var added = operation.Columns.Where(id => !sheet.HasColumn(id)).ToList();
        if (added.Count == 0)
        {
            return;
        }

        if (sheet.Columns.Count + added.Count > Workbook.MaxColumns)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        var anchor = operation.After is null ? -1 : sheet.Columns.FindIndex(c => c.Id == operation.After);
        var position = operation.After is not null && anchor < 0 ? Math.Min(operation.At, sheet.Columns.Count) : anchor + 1;
        sheet.Columns.InsertRange(position, added.Select(id => new SheetColumn(id)));
        Log(operation with { Columns = added, At = position });
    }

    private void ApplyDeleteColumns(Sheet sheet, DeleteColumns operation, int index)
    {
        var kept = Keep(operation.Columns, index, id => ColumnProblem(sheet.Id, id)).Where(sheet.HasColumn).ToList();
        if (kept.Count == 0)
        {
            return;
        }

        if (kept.Count == sheet.Columns.Count)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        sheet.Columns.RemoveAll(c => kept.Contains(c.Id));
        foreach (var row in sheet.Rows.Values)
        {
            kept.ForEach(id => row.Cells.Remove(id));
        }

        ForgetCheckOuts(target => kept.Exists(id => IsInColumn(target, sheet.Id, id)));
        Log(operation with { Columns = kept });
    }

    private void ApplyResizeRow(Sheet sheet, ResizeRow operation, int index)
    {
        if (!sheet.Rows.TryGetValue(operation.Row, out var row))
        {
            Drop(index, DropReasons.Deleted);
            return;
        }

        row.Height = operation.Size;
        row.Changed = true;
        Log(operation);
    }

    private void ApplyResizeColumn(Sheet sheet, ResizeColumn operation, int index)
    {
        var column = sheet.Columns.FindIndex(c => c.Id == operation.Column);
        if (column < 0)
        {
            Drop(index, DropReasons.Deleted);
            return;
        }

        sheet.Columns[column] = new SheetColumn(operation.Column, operation.Size);
        Log(operation);
    }

    private void ApplyInsertSheet(InsertSheet operation, int index)
    {
        if (Find(operation.Sheet) is not null)
        {
            return;
        }

        if (_sheets.Count >= Workbook.MaxSheets)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        var name = Workbook.UniqueSheetName(operation.Name, _sheets.Select(s => s.Name));
        var sheet = new Sheet(new SheetInfo { Id = operation.Sheet, Name = name, Columns = operation.Columns.Select(id => new SheetColumn(id)).ToList() }, []);
        var anchor = _sheets.FindIndex(s => s.Id == operation.After);
        _sheets.Insert(anchor < 0 ? _sheets.Count : anchor + 1, sheet);
        Log(operation with { Name = name });
    }

    private void ApplyRename(Sheet sheet, RenameSheet operation, int index)
    {
        if (GuardWholeDocument() is { } why)
        {
            Drop(index, why);
            return;
        }

        sheet.Name = Workbook.UniqueSheetName(operation.Name, _sheets.Where(s => s != sheet).Select(s => s.Name));
        Log(operation with { Name = sheet.Name });
    }

    private void ApplyDeleteSheet(Sheet sheet, DeleteSheet operation, int index)
    {
        var why = SheetProblem(sheet.Id) ?? (_sheets.Count == 1 ? DropReasons.Limit : null);
        if (why is not null)
        {
            Drop(index, why);
            return;
        }

        _sheets.Remove(sheet);
        _structure.RemoveAll(s => s.SheetId == sheet.Id);
        _deletedSheets.Add(sheet.Id);
        ForgetCheckOuts(target => target.StartsWith(sheet.Id + "/", StringComparison.Ordinal));
        Log(operation);
    }

    private List<T> Keep<T>(IReadOnlyList<T> items, int index, Func<T, string?> problem)
    {
        var kept = new List<T>(items.Count);
        var dropped = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (var i = 0; i < items.Count; i++)
        {
            if (problem(items[i]) is not { } why)
            {
                kept.Add(items[i]);
                continue;
            }

            if (!dropped.TryGetValue(why, out var indexes))
            {
                dropped[why] = indexes = [];
            }

            indexes.Add(i);
        }

        foreach (var (why, indexes) in dropped)
        {
            Drop(index, why, indexes);
        }

        return kept;
    }

    private string? Problem(Sheet sheet, string rowId, string columnId, bool content) =>
        sheet.Rows.TryGetValue(rowId, out var row) && sheet.HasColumn(columnId) ? CellProblem(sheet, row, columnId, content) : DropReasons.Deleted;

    private string? CellProblem(Sheet sheet, Row row, string columnId, bool content) =>
        content ? BlockedBy(Workbook.CellTarget(sheet.Id, row.Id, columnId), row.Unit) : GuardReason(row.Unit);

    private string? RowProblem(Sheet sheet, Row row) => BlockedBy($"{sheet.Id}/{row.Id}", row.Unit);

    private string? ColumnProblem(string sheetId, string columnId) =>
        State.CheckOuts.Exists(c => c.Client != Request.Client && IsInColumn(c.Target, sheetId, columnId)) ? DropReasons.CheckedOut : GuardWholeDocument();

    private string? SheetProblem(string sheetId) =>
        State.HeldByOther(sheetId, Request.Client) is not null ? DropReasons.CheckedOut : GuardWholeDocument();

    private static bool IsInColumn(string target, string sheetId, string columnId) =>
        target.StartsWith(sheetId + "/", StringComparison.Ordinal) && target.EndsWith("/" + columnId, StringComparison.Ordinal);

    private void ForgetCheckOuts(Func<string, bool> matches) => State.CheckOuts.RemoveAll(c => matches(c.Target));

    private void Touch(Row row)
    {
        row.Revision = NextRevision;
        row.ChangedBy = Request.Client;
        row.Changed = true;
    }

    private void Log(SheetOperation operation) => Applied.Add(operation with { Group = null });

    private Sheet? Find(string id) => _sheets.Find(s => s.Id == id);

    private sealed class Sheet(SheetInfo info, IReadOnlyList<SheetRow> rows)
    {
        public string Id { get; } = info.Id;

        public string Name { get; set; } = info.Name;

        public long RowCount { get; set; } = info.RowCount;

        public List<SheetColumn> Columns { get; } = [.. info.Columns];

        public int FrozenRows { get; set; } = info.FrozenRows;

        public int FrozenColumns { get; set; } = info.FrozenColumns;

        public Dictionary<string, Row> Rows { get; } = rows.ToDictionary(r => r.Id, r => new Row(r), StringComparer.Ordinal);

        public bool HasColumn(string id) => Columns.Exists(c => c.Id == id);

        public SheetInfo ToInfo() => new() { Id = Id, Name = Name, RowCount = RowCount, Columns = Columns, FrozenRows = FrozenRows, FrozenColumns = FrozenColumns };

        public IReadOnlyList<SheetRow> ChangedRows() => Rows.Values.Where(r => r.Changed).Select(r => new SheetRow
        {
            Id = r.Id,
            Position = r.Position,
            Revision = r.Revision,
            ChangedBy = r.ChangedBy,
            Height = r.Height,
            Cells = r.Cells.Where(c => HasColumn(c.Key)).ToDictionary(StringComparer.Ordinal),
        }).ToList();
    }

    private sealed class Row(SheetRow row)
    {
        public string Id { get; } = row.Id;

        public long Position { get; set; } = row.Position;

        public long Revision { get; set; } = row.Revision;

        public string? ChangedBy { get; set; } = row.ChangedBy;

        public int? Height { get; set; } = row.Height;

        public Dictionary<string, SheetCell> Cells { get; } = new(row.Cells, StringComparer.Ordinal);

        public bool Changed { get; set; }

        public ChangedUnit Unit => new(Revision, ChangedBy);

        public void Set(string column, SheetCell cell)
        {
            if (cell.IsEmpty)
            {
                Cells.Remove(column);
            }
            else
            {
                Cells[column] = cell;
            }
        }
    }
}
