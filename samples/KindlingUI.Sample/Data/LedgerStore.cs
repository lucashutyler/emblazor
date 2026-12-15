using System.Data;
using System.Globalization;

namespace KindlingUI.Sample.Data;

/// <summary>
/// A million-row sheet, as a reference for writing an <see cref="IWorkbookStore"/> over a database. This one keeps its
/// tables in memory, and makes up a row until somebody edits it.
///
/// The hard part is finding a row by position when rows can be inserted anywhere: numbering them would renumber half
/// the sheet on every insert, and counting them would read half of it on every scroll. Here rows are grouped in blocks
/// of up to <see cref="BlockSize"/>. A row has an order within its block and a block knows how many rows it has, so a
/// position is found from a few hundred counts, and an insert renumbers one block. In a database that is a table of
/// blocks (id, sheet, order, count) and a table of rows (id, sheet, block, order, revision, changed by, height, cells),
/// with indexes on the order of each.
/// </summary>
public sealed class LedgerStore : IWorkbookStore
{
    private const int BlockSize = 2000;
    private const string LedgerId = "ledger";

    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<Block>> _sheets = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Sheet, string Row), SheetRow> _rows = [];
    private readonly Dictionary<(string Sheet, string Row), Block> _blockOf = [];
    private readonly List<Block> _original;
    private readonly List<WorkbookLogEntry> _log = [];
    private readonly int _originalRows;
    private WorkbookHeader _header;
    private bool _hasOriginal = true;

    public LedgerStore(IConfiguration configuration)
    {
        _originalRows = configuration.GetValue("Gallery:LedgerRows", 1_000_000);
        _original = Enumerable.Range(0, (_originalRows + BlockSize - 1) / BlockSize)
            .Select(i => new Block { First = i * BlockSize, Count = Math.Min(BlockSize, _originalRows - i * BlockSize) })
            .ToList();
        _sheets.Add(LedgerId, [.. _original]);
        _header = new WorkbookHeader
        {
            Sheets =
            [
                new SheetInfo
                {
                    Id = LedgerId,
                    Name = "Ledger",
                    RowCount = _originalRows,
                    FrozenRows = 1,
                    Columns = Enumerable.Range(1, 12).Select(i => new SheetColumn($"c{i}", i == 3 ? 160 : null)).ToList(),
                },
            ],
        };
    }

    public ValueTask<WorkbookHeader> GetHeaderAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return ValueTask.FromResult(_header);
        }
    }

    public ValueTask<IReadOnlyList<SheetRow>> ReadRangeAsync(string sheetId, long top, int count, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var rows = new List<SheetRow>(count);
            var start = 0L;
            foreach (var block in _sheets[sheetId])
            {
                for (var i = top + rows.Count - start; i < block.Count && rows.Count < count; i++)
                {
                    rows.Add(Row(sheetId, block.IdAt((int)i)) with { Position = start + i });
                }

                if (rows.Count == count)
                {
                    break;
                }

                start += block.Count;
            }

            return ValueTask.FromResult<IReadOnlyList<SheetRow>>(rows);
        }
    }

    public ValueTask<IReadOnlyList<SheetRow>> GetRowsAsync(string sheetId, IReadOnlyCollection<string> rowIds, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var starts = new Dictionary<Block, long>();
            var start = 0L;
            foreach (var block in _sheets[sheetId])
            {
                starts.Add(block, start);
                start += block.Count;
            }

            var rows = new List<SheetRow>(rowIds.Count);
            foreach (var id in rowIds)
            {
                if (BlockOf(sheetId, id) is { } block)
                {
                    rows.Add(Row(sheetId, id) with { Position = starts[block] + block.IndexOf(id) });
                }
            }

            return ValueTask.FromResult<IReadOnlyList<SheetRow>>(rows);
        }
    }

    public ValueTask<IReadOnlyList<WorkbookLogEntry>> ReadLogAsync(long revision, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return ValueTask.FromResult<IReadOnlyList<WorkbookLogEntry>>(_log.Where(entry => entry.Revision > revision).ToList());
        }
    }

    public async ValueTask<SheetAggregate?> AggregateAsync(SheetRangeQuery range, CancellationToken cancellationToken = default)
    {
        var ends = await GetRowsAsync(range.SheetId, [range.FirstRowId, range.LastRowId], cancellationToken);
        if (ends.Select(r => r.Id).Distinct().Count() < (range.FirstRowId == range.LastRowId ? 1 : 2))
        {
            return null;
        }

        lock (_gate)
        {
            var (sum, count, min, max) = (0d, 0L, double.MaxValue, double.MinValue);
            var (from, to) = (ends.Min(r => r.Position), ends.Max(r => r.Position));
            var start = 0L;
            foreach (var block in _sheets[range.SheetId])
            {
                for (var i = Math.Max(0, from - start); i < block.Count && start + i <= to; i++)
                {
                    var id = block.IdAt((int)i);
                    foreach (var column in range.ColumnIds)
                    {
                        var cell = _rows.TryGetValue((range.SheetId, id), out var saved) ? saved.Cells.GetValueOrDefault(column) : OriginalCell(range.SheetId == LedgerId ? Number(id) : -1, column);
                        if (cell?.Formula is not null)
                        {
                            return null;
                        }

                        if (cell?.Value is double value)
                        {
                            (sum, count, min, max) = (sum + value, count + 1, Math.Min(min, value), Math.Max(max, value));
                        }
                    }
                }

                start += block.Count;
            }

            return count == 0 ? new SheetAggregate(0, 0, null, null) : new SheetAggregate(sum, count, min, max);
        }
    }

    public ValueTask CommitAsync(WorkbookCommit commit, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_header.Revision != commit.ExpectedRevision)
            {
                throw new DBConcurrencyException("Somebody else saved this workbook first.");
            }

            foreach (var sheet in commit.DeletedSheets)
            {
                _sheets.Remove(sheet);
                foreach (var key in _rows.Keys.Concat(_blockOf.Keys).Where(key => key.Sheet == sheet).ToList())
                {
                    _rows.Remove(key);
                    _blockOf.Remove(key);
                }

                _hasOriginal &= sheet != LedgerId;
            }

            foreach (var sheet in commit.Header.Sheets)
            {
                _sheets.TryAdd(sheet.Id, []);
            }

            foreach (var change in commit.Structure)
            {
                Delete(change);
                Insert(change);
            }

            foreach (var (sheet, rows) in commit.Rows)
            {
                foreach (var row in rows)
                {
                    _rows[(sheet, row.Id)] = row;
                }
            }

            if (commit.LogEntry is { } entry)
            {
                _log.Add(entry);
            }

            _log.RemoveAll(entry => entry.Revision <= commit.TrimLogThrough);
            _header = commit.Header;
            return ValueTask.CompletedTask;
        }
    }

    private void Delete(RowStructureChange change)
    {
        foreach (var group in change.DeletedRowIds.GroupBy(id => BlockOf(change.SheetId, id)).Where(g => g.Key is not null).ToList())
        {
            var block = group.Key!;
            var deleted = group.ToHashSet(StringComparer.Ordinal);
            Own(change.SheetId, block).RemoveAll(deleted.Contains);
            foreach (var id in deleted)
            {
                _blockOf.Remove((change.SheetId, id));
                _rows.Remove((change.SheetId, id));
            }

            block.Count = block.Ids!.Count;
        }

        _sheets[change.SheetId].RemoveAll(block => block.Count == 0);
    }

    private void Insert(RowStructureChange change)
    {
        if (change.InsertedRowIds.Count == 0)
        {
            return;
        }

        var blocks = _sheets[change.SheetId];
        var (place, offset) = (0, change.Position);
        while (place < blocks.Count && offset > blocks[place].Count)
        {
            offset -= blocks[place++].Count;
        }

        if (place < blocks.Count && blocks[place].Count + change.InsertedRowIds.Count <= BlockSize)
        {
            Own(change.SheetId, blocks[place]).InsertRange((int)offset, change.InsertedRowIds);
            Claim(change.SheetId, blocks[place]);
            return;
        }

        List<string> rest = [];
        if (place < blocks.Count)
        {
            var ids = Own(change.SheetId, blocks[place]);
            rest = ids.GetRange((int)offset, ids.Count - (int)offset);
            ids.RemoveRange((int)offset, rest.Count);
            blocks[place].Count = ids.Count;
        }

        var added = change.InsertedRowIds.Chunk(BlockSize).Append([.. rest]).Where(ids => ids.Length > 0).Select(ids => new Block { Ids = [.. ids] }).ToList();
        added.ForEach(block => Claim(change.SheetId, block));
        blocks.InsertRange(Math.Min(place + 1, blocks.Count), added);
        blocks.RemoveAll(block => block.Count == 0);
    }

    /// <summary>The ids of a block that is about to change, written out if nobody has changed it before.</summary>
    private List<string> Own(string sheet, Block block)
    {
        if (block.Ids is null)
        {
            block.Ids = Enumerable.Range(0, block.Count).Select(block.IdAt).ToList();
            Claim(sheet, block);
        }

        return block.Ids;
    }

    private void Claim(string sheet, Block block)
    {
        block.Count = block.Ids!.Count;
        foreach (var id in block.Ids)
        {
            _blockOf[(sheet, id)] = block;
        }
    }

    private Block? BlockOf(string sheet, string id)
    {
        if (_blockOf.TryGetValue((sheet, id), out var block))
        {
            return block;
        }

        var number = sheet == LedgerId ? Number(id) : -1;
        return number >= 0 && _original[number / BlockSize] is { Ids: null } original && _sheets.ContainsKey(sheet) ? original : null;
    }

    private SheetRow Row(string sheet, string id)
    {
        if (_rows.TryGetValue((sheet, id), out var saved))
        {
            return saved;
        }

        var number = sheet == LedgerId ? Number(id) : -1;
        return new SheetRow
        {
            Id = id,
            Cells = number < 0 ? new Dictionary<string, SheetCell>() : Enumerable.Range(1, 12).Select(i => $"c{i}")
                .Select(column => (column, cell: OriginalCell(number, column)))
                .Where(c => c.cell is not null)
                .ToDictionary(c => c.column, c => c.cell!, StringComparer.Ordinal),
        };
    }

    private int Number(string id) =>
        _hasOriginal && id.Length > 1 && id[0] == 'r' && id[1] != '0' && int.TryParse(id.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 1 && number <= _originalRows ? number - 1 : -1;

    private static SheetCell? OriginalCell(int number, string column) => (number, column) switch
    {
        (< 0, _) => null,
        (0, "c1") => Text("Entry"),
        (0, "c2") => Text("Date"),
        (0, "c3") => Text("Account"),
        (0, "c4") => Text("Debit"),
        (0, "c5") => Text("Credit"),
        (0, "c6") => Text("Net"),
        (0, "c8") => Text("All debits"),
        (0, "c9") => new SheetCell { Formula = "=SUM({c4.*}:{c4.*})" },
        (0, _) => null,
        (_, "c1") => new SheetCell { Value = (double)number },
        (_, "c2") => new SheetCell { Value = 43831d + number / 400, Format = Dates },
        (_, "c3") => Text((number % 5) switch { 0 => "Travel", 1 => "Payroll", 2 => "Equipment", 3 => "Software", _ => "Rent" }),
        (_, "c4") => new SheetCell { Value = Debit(number) },
        (_, "c5") => new SheetCell { Value = Credit(number) },
        (_, "c6") => new SheetCell { Formula = $"={{c4.r{number + 1}}}-{{c5.r{number + 1}}}", Value = Math.Round(Debit(number) - Credit(number), 2) },
        _ => null,
    };

    private static readonly SheetCellFormat Dates = new() { Number = SheetNumberFormat.Date };

    private static SheetCell Text(string text) => new() { Value = text };

    private static double Debit(long number) => number * 7919 % 90000 / 100d;

    private static double Credit(long number) => number * 104729 % 70000 / 100d;

    private sealed class Block
    {
        /// <summary>The number of the first row, while these are still the rows the sheet started with.</summary>
        public int First { get; init; }

        public int Count { get; set; }

        public List<string>? Ids { get; set; }

        public string IdAt(int index) => Ids is null ? $"r{First + index + 1}" : Ids[index];

        public int IndexOf(string id) => Ids?.IndexOf(id) ?? int.Parse(id.AsSpan(1), CultureInfo.InvariantCulture) - 1 - First;
    }
}
