using System.Text;
using System.Text.Json;

namespace KindlingUI.Documents;

/// <summary>What a document held in one value keeps besides its content: its revision, its recent changes and who is editing what.</summary>
internal sealed class DocumentHistory
{
    public long Revision { get; set; }

    public SyncState Sync { get; set; } = new();

    public List<LogEntry> Log { get; init; } = [];

    /// <summary>The other tabs' change sets after <paramref name="since"/>, or null when the log doesn't go back that far.</summary>
    public IReadOnlyList<LoggedChange>? ChangesSince(string client, long since) =>
        since < Sync.LogStart ? null : Log.Where(e => e.Revision > since && e.Client != client).Select(e => LoggedChange.From(e.Revision, e.Content)).ToList();

    /// <summary>
    /// Applies a change set through the session <paramref name="open"/> creates, unless it has been applied before.
    /// Returns what to answer, and whether there is something to store.
    /// </summary>
    public (SyncAnswer Answer, bool Stored) Apply<TOperation>(
        ChangeRequest request, IReadOnlyList<TOperation> operations, DateTimeOffset now, Func<ChangeSession<TOperation>> open)
        where TOperation : class, IDocumentOperation
    {
        var session = open();
        var changes = ChangesSince(request.Client, request.Since);
        var answer = new SyncAnswer { Seq = request.Sequence, Changes = changes, Reload = changes is null ? true : null };
        if (session.FindDuplicate() is { } duplicate)
        {
            return (answer with
            {
                Revision = Revision,
                Saved = duplicate.Revision,
                Dropped = duplicate.Sequence == request.Sequence ? duplicate.Dropped : [],
                Checkouts = SyncAnswer.View(Sync, request.Client, now),
            }, false);
        }

        session.Run(operations);
        Revision = session.NextRevision;
        if (session.Applied.Count > 0)
        {
            AddToLog(session.Applied, request.Client);
        }

        return (answer with { Revision = Revision, Saved = Revision, Dropped = session.Dropped, Checkouts = SyncAnswer.View(Sync, request.Client, now) }, true);
    }

    private void AddToLog<TOperation>(IReadOnlyList<TOperation> operations, string client)
    {
        var content = JsonSerializer.Serialize(new { Ops = operations }, DocumentJson.Options);
        if (Encoding.UTF8.GetByteCount(content) > DocumentLimits.MaxLoggedOperationBytes)
        {
            content = """{"touched":true}""";
        }

        Log.Add(new LogEntry(Revision, client, content));
        var through = Sync.RecordLogged(Revision, Encoding.UTF8.GetByteCount(content));
        Log.RemoveAll(e => e.Revision <= through);
    }
}

internal sealed record LogEntry(long Revision, string Client, string Content);
