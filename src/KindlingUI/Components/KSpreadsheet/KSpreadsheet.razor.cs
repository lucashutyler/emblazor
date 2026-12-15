using System.Globalization;
using KindlingUI.Actions;
using KindlingUI.Binding;
using KindlingUI.Documents;
using Microsoft.AspNetCore.WebUtilities;

namespace KindlingUI;

/// <summary>
/// A spreadsheet that saves as it's edited. The page shows a range of the sheet as a table; with JavaScript it becomes
/// an editable grid that loads more rows as they come near, however many the store has.
/// </summary>
public partial class KSpreadsheet : DocumentToolBase
{
    private const int InitialRows = 100;
    private const int MaxAttempts = 3;
    private const int StaticColumns = 26;
    private const int MaxFormulaRows = 5000;

    private WorkbookHeader? _header;
    private SheetInfo _sheet = default!;
    private RangeAnswer _range = default!;
    private int _left;

    /// <summary>
    /// Opens the workbook: a <see cref="Workbook"/>, or your own <see cref="IWorkbookStore"/> for sheets too large to
    /// load whole. Called to render the page and for every read, but not for a save.
    /// </summary>
    [Parameter, EditorRequired] public Func<CancellationToken, Task<IWorkbookStore>> DocumentProvider { get; set; } = default!;

    /// <summary>Stores a change set. Without it the spreadsheet is read-only.</summary>
    [Parameter] public EventCallback<WorkbookChanges> OnSave { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public SpreadsheetClasses? Classes { get; set; }

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private string FormName => FormNameFor("kspreadsheet", Name);

    private string QueryPrefix => Name is null ? "" : Name + ".";

    private EditorStrings Text => Strings.Editors;

    private protected override bool CanSave => OnSave.HasDelegate;

    private static string Language => CultureInfo.CurrentCulture.Name;

    private static string? Currency => IntlNumberFormat.CurrencyOf(CultureInfo.CurrentCulture);

    protected override async Task OnParametersSetAsync()
    {
        if (IsActionRequest)
        {
            return;
        }

        // As for a read: the header and the rows have to be of one revision, or the first sync would apply changes twice.
        for (var attempt = 1; ; attempt++)
        {
            var store = await DocumentProvider(Aborted);
            _header = await store.GetHeaderAsync(Aborted);
            if (_header.Sheets.Count == 0)
            {
                throw new InvalidOperationException($"The workbook '{DocumentId}' has no sheets. Add one with Workbook.AddSheet.");
            }

            try
            {
                await ReadPageAsync(store, _header);
            }
            catch (Exception) when (attempt < MaxAttempts && !Aborted.IsCancellationRequested)
            {
                if (await HasChangedAsync(store, _header))
                {
                    continue;
                }

                throw;
            }

            if (attempt == MaxAttempts || !await HasChangedAsync(store, _header))
            {
                return;
            }
        }
    }

    private async Task<bool> HasChangedAsync(IWorkbookStore store, WorkbookHeader header) => (await store.GetHeaderAsync(Aborted)).Revision != header.Revision;

    private async Task ReadPageAsync(IWorkbookStore store, WorkbookHeader header)
    {
        var query = QueryHelpers.ParseQuery(new Uri(Navigation.Uri).Query);
        _sheet = header.Sheets.FirstOrDefault(s => s.Id == query.GetValueOrDefault(QueryPrefix + "sheet")) ?? header.Sheets[0];
        var top = Math.Min(ParsePosition(query.GetValueOrDefault(QueryPrefix + "row")), Math.Max(0, _sheet.RowCount - 1));
        _left = (int)Math.Min(ParsePosition(query.GetValueOrDefault(QueryPrefix + "col")), Math.Max(0, _sheet.Columns.Count - 1));
        _range = await ReadRangeAsync(store, header, _sheet, top, InitialRows);
        if (IsStaticPreview)
        {
            _range = await ReadPreviewAsync(store, header, _range);
        }
    }

    // Nothing answers a read in a static preview, so as much of every sheet as fits is embedded.
    private async Task<RangeAnswer> ReadPreviewAsync(IWorkbookStore store, WorkbookHeader header, RangeAnswer shown)
    {
        var others = new List<RangeAnswer>();
        var budget = DocumentLimits.MaxEmbeddedBytes;
        foreach (var sheet in header.Sheets.OrderByDescending(s => s.Id == _sheet.Id))
        {
            var range = await ReadRangeAsync(store, header, sheet, 0, (int)Math.Min(sheet.RowCount, DocumentLimits.MaxRangeCells / sheet.Columns.Count));
            budget -= ToJson(range).Length;
            if (budget < 0)
            {
                break;
            }

            others.Add(range);
        }

        return shown with { More = others };
    }

    private static long ParsePosition(string? text) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var oneBased) ? Math.Max(0, oneBased - 1) : 0;

    private string Link(string sheetId, long row, int column) => Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
    {
        [QueryPrefix + "sheet"] = sheetId == _header!.Sheets[0].Id ? null : sheetId,
        [QueryPrefix + "row"] = row == 0 ? null : row + 1,
        [QueryPrefix + "col"] = column == 0 ? null : column + 1,
    });

    private protected override async Task SaveAsync(KindlingAction action, ChangeRequest request)
    {
        var operations = await ChangeRequest.ReadOperationsAsync<SheetOperation>(action, o => o.IsValid(), Aborted);
        var changes = new WorkbookChanges(DocumentId, operations, request, Time);
        await OnSave.InvokeAsync(changes);
        AnswerSave(changes.Answer, changes.Rejection, nameof(KSpreadsheet));
    }

    private protected override async Task ReadAsync(KindlingAction action)
    {
        var client = ChangeRequest.ParseClient(action);
        var since = ChangeRequest.ParseNumber(action, ChangeRequest.SinceField);
        Func<IWorkbookStore, WorkbookHeader, Task<RangeAnswer>>? read = action.Type switch
        {
            "sync" => null,
            "range" => ParseRange(action),
            "aggregate" => ParseAggregate(action),
            _ => throw new BadRequestException("Unknown spreadsheet action."),
        };

        // The parts of an answer are separate reads, so one that a save slipped into is read again.
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var store = await DocumentProvider(Aborted);
            var header = await store.GetHeaderAsync(Aborted);
            var state = SyncState.Parse(header.SyncState);
            IReadOnlyList<LoggedChange>? changes;
            RangeAnswer answer;
            try
            {
                changes = await WorkbookSync.ChangesSinceAsync(store, state, client, since, Aborted);
                answer = read is null ? new RangeAnswer() : await read(store, header);
            }
            catch (Exception) when (!Aborted.IsCancellationRequested)
            {
                // A store may fail on a sheet that was deleted after the header was read.
                if (await HasChangedAsync(store, header))
                {
                    continue;
                }

                throw;
            }

            if (await HasChangedAsync(store, header))
            {
                continue;
            }

            Answer(answer with
            {
                Revision = header.Revision,
                Changes = changes,
                Reload = changes is null ? true : null,
                Checkouts = SyncAnswer.View(state, client, Now),
                Sheets = changes is null || action.Single("k.header") == "1" ? header.Sheets : null,
            });
            return;
        }

        Kindling.SetResult(ActionResponse.Failure(StatusCodes.Status503ServiceUnavailable, Strings.LoadError));
    }

    private static Func<IWorkbookStore, WorkbookHeader, Task<RangeAnswer>> ParseRange(KindlingAction action)
    {
        var sheetId = ParseId(action, "k.sheet");
        var anchor = action.Single("k.anchor") is null ? null : ParseId(action, "k.anchor");
        var position = ChangeRequest.ParseNumber(action, anchor is null ? "k.top" : "k.before");
        var count = ChangeRequest.ParseNumber(action, "k.count");
        return async (store, header) =>
        {
            if (header.Sheets.FirstOrDefault(s => s.Id == sheetId) is not { } sheet)
            {
                return new RangeAnswer { Sheet = sheetId };
            }

            var top = position;
            if (anchor is not null)
            {
                var row = await store.GetRowsAsync(sheetId, [anchor], default);
                top = row.Count == 0 ? 0 : Math.Max(0, row[0].Position - position);
            }

            return await ReadRangeAsync(store, header, sheet, top, count);
        };
    }

    private static Func<IWorkbookStore, WorkbookHeader, Task<RangeAnswer>> ParseAggregate(KindlingAction action)
    {
        var columns = action.Single("k.columns")?.Split(' ') ?? [];
        if (columns.Length is 0 or > Workbook.MaxColumns || !columns.All(DocumentJson.IsId) || columns.Distinct(StringComparer.Ordinal).Count() != columns.Length)
        {
            throw new BadRequestException("The columns aren't valid.");
        }

        var query = new SheetRangeQuery(ParseId(action, "k.sheet"), ParseId(action, "k.first"), ParseId(action, "k.last"), columns);
        return async (store, header) =>
        {
            var sheet = header.Sheets.FirstOrDefault(s => s.Id == query.SheetId);
            var total = sheet is not null && columns.All(id => sheet.Columns.Any(c => c.Id == id)) ? await store.AggregateAsync(query) : null;

            // A sum too large for a number can't be sent. Without a total the formula shows that it has none.
            return new RangeAnswer { Sheet = query.SheetId, Aggregate = total is { } found && double.IsFinite(found.Sum) ? found : null };
        };
    }

    private static string ParseId(KindlingAction action, string field) =>
        action.Single(field) is { } id && DocumentJson.IsId(id) ? id : throw new BadRequestException($"The field {field} isn't an id.");

    private static async Task<RangeAnswer> ReadRangeAsync(IWorkbookStore store, WorkbookHeader header, SheetInfo sheet, long top, long count)
    {
        var rows = await store.ReadRangeAsync(sheet.Id, top, (int)Math.Clamp(count, 1, Math.Max(1, DocumentLimits.MaxRangeCells / sheet.Columns.Count)));
        var columns = sheet.Columns.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var positions = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
        foreach (var group in rows.SelectMany(r => FormulaReferences.RowsIn(r.Cells.Values, sheet.Id)).Distinct().Take(MaxFormulaRows).GroupBy(r => r.Sheet))
        {
            if (header.Sheets.Any(s => s.Id == group.Key))
            {
                var referred = await store.GetRowsAsync(group.Key, group.Select(r => r.Row).ToList());
                positions[group.Key] = referred.ToDictionary(r => r.Id, r => r.Position, StringComparer.Ordinal);
            }
        }

        return new RangeAnswer
        {
            Revision = header.Revision,
            Sheet = sheet.Id,
            RowCount = sheet.RowCount,
            Top = top,
            Rows = rows.Select(r => new RangeRow(r.Id, r.Height, r.Cells.Where(c => columns.Contains(c.Key)).ToDictionary(StringComparer.Ordinal))).ToList(),
            Positions = positions.Count == 0 ? null : positions,
        };
    }

    private string DisplayOf(SheetCell? cell) => SheetCellText.Format(cell, CultureInfo.CurrentCulture);

    internal sealed record RangeAnswer
    {
        public long Revision { get; init; }

        public string? Sheet { get; init; }

        public long? RowCount { get; init; }

        public long? Top { get; init; }

        public IReadOnlyList<RangeRow>? Rows { get; init; }

        /// <summary>Where the rows are that formulas in the range refer to, by sheet and row id.</summary>
        public IReadOnlyDictionary<string, Dictionary<string, long>>? Positions { get; init; }

        public SheetAggregate? Aggregate { get; init; }

        public IReadOnlyList<SheetInfo>? Sheets { get; init; }

        public IReadOnlyList<LoggedChange>? Changes { get; init; }

        public IReadOnlyList<CheckOutView>? Checkouts { get; init; }

        public bool? Reload { get; init; }

        /// <summary>In a static preview, the ranges that can't be asked for later.</summary>
        public IReadOnlyList<RangeAnswer>? More { get; init; }
    }

    internal sealed record RangeRow(string Id, int? Height, Dictionary<string, SheetCell> Cells);
}
