using System.Text;
using System.Text.Json;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// One change set from a <see cref="KSpreadsheet"/>. Call <see cref="ApplyTo"/> or <see cref="ApplyToAsync"/> and store
/// the result, or <see cref="Reject"/> it. A handler that does neither fails the save.
/// </summary>
public sealed class WorkbookChanges
{
    private readonly ChangeRequest _request;
    private readonly TimeProvider _time;

    internal WorkbookChanges(string documentId, IReadOnlyList<SheetOperation> operations, ChangeRequest request, TimeProvider time)
    {
        DocumentId = documentId;
        Operations = operations;
        _request = request;
        _time = time;
    }

    public string DocumentId { get; }

    /// <summary>What was changed, for auditing or refusing. Not every operation is necessarily kept.</summary>
    public IReadOnlyList<SheetOperation> Operations { get; }

    internal SyncAnswer? Answer { get; private set; }

    internal string? Rejection { get; private set; }

    /// <summary>Refuses the change set. The editor stops saving and shows the message.</summary>
    public void Reject(string message) => Rejection = message;

    /// <summary>Applies the change set to a workbook held in one value. Returns false when there is nothing to store.</summary>
    public bool ApplyTo(Workbook workbook)
    {
        // A Workbook answers every store call synchronously, so this never blocks.
        return ApplyToAsync(workbook).GetAwaiter().GetResult();
    }

    /// <summary>Applies the change set to a store, reading and writing only the rows it names. Returns false when nothing was written.</summary>
    public async Task<bool> ApplyToAsync(IWorkbookStore store, CancellationToken cancellationToken = default)
    {
        var header = await store.GetHeaderAsync(cancellationToken);
        var state = SyncState.Parse(header.SyncState);
        var now = _time.GetUtcNow();
        var rows = new Dictionary<string, IReadOnlyList<SheetRow>>(StringComparer.Ordinal);
        foreach (var (sheetId, ids) in WorkbookChangeSession.NamedRows(Operations))
        {
            if (ids.Count > 0 && header.Sheets.Any(s => s.Id == sheetId))
            {
                rows[sheetId] = await store.GetRowsAsync(sheetId, ids, cancellationToken);
            }
        }

        var session = new WorkbookChangeSession(_request, header, state, now, rows);
        var changes = await WorkbookSync.ChangesSinceAsync(store, state, _request.Client, _request.Since, cancellationToken);
        if (session.FindDuplicate() is { } duplicate)
        {
            Answer = new SyncAnswer
            {
                Seq = _request.Sequence,
                Revision = header.Revision,
                Saved = duplicate.Revision,
                Dropped = duplicate.Sequence == _request.Sequence ? duplicate.Dropped : [],
                Changes = changes,
                Reload = changes is null ? true : null,
                Checkouts = SyncAnswer.View(state, _request.Client, now),
            };
            return false;
        }

        session.Run(Operations);
        var logEntry = ToLogEntry(session);
        var trimLogThrough = logEntry is null ? state.LogStart : state.RecordLogged(session.NextRevision, Encoding.UTF8.GetByteCount(logEntry.Content));
        await store.CommitAsync(session.ToCommit(logEntry, trimLogThrough), cancellationToken);

        Answer = new SyncAnswer
        {
            Seq = _request.Sequence,
            Revision = session.NextRevision,
            Saved = session.NextRevision,
            Dropped = session.Dropped,
            Changes = changes,
            Reload = changes is null ? true : null,
            Checkouts = SyncAnswer.View(state, _request.Client, now),
        };
        return true;
    }

    private WorkbookLogEntry? ToLogEntry(WorkbookChangeSession session)
    {
        if (session.Applied.Count == 0)
        {
            return null;
        }

        var content = JsonSerializer.Serialize(new LoggedContent(session.Applied, null), DocumentJson.Options);
        if (Encoding.UTF8.GetByteCount(content) > DocumentLimits.MaxLoggedOperationBytes)
        {
            content = JsonSerializer.Serialize(new LoggedContent(null, session.Applied.Select(o => o.Sheet).Distinct(StringComparer.Ordinal).ToList()), DocumentJson.Options);
        }

        return new WorkbookLogEntry(session.NextRevision, _request.Client, content);
    }

    private sealed record LoggedContent(IReadOnlyList<SheetOperation>? Ops, IReadOnlyList<string>? Touched);
}

internal static class WorkbookSync
{
    /// <summary>The other tabs' change sets after <paramref name="since"/>, or null when the log doesn't go back that far.</summary>
    public static async Task<IReadOnlyList<LoggedChange>?> ChangesSinceAsync(IWorkbookStore store, SyncState state, string client, long since, CancellationToken cancellationToken)
    {
        if (since < state.LogStart)
        {
            return null;
        }

        var entries = await store.ReadLogAsync(since, cancellationToken);
        return entries.Where(e => e.Client != client).Select(LoggedChange.From).ToList();
    }
}
