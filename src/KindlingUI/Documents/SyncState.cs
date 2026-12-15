using System.Text.Json;

namespace KindlingUI.Documents;

/// <summary>
/// What is stored with a document, besides its content, so that saves can be repeated safely and other tabs can catch
/// up (ADR 0013). It is document data in the consumer's storage, never server memory.
/// </summary>
internal sealed class SyncState
{
    public List<WriterEntry> Writers { get; init; } = [];

    public List<CheckOutEntry> CheckOuts { get; init; } = [];

    /// <summary>The log answers for every revision after this one.</summary>
    public long LogStart { get; set; }

    /// <summary>How many logged entries there are, and their size, so trimming needs no read of the log.</summary>
    public List<LogSize> LogSizes { get; init; } = [];

    public static SyncState Parse(string? json) =>
        string.IsNullOrEmpty(json) ? new SyncState() : JsonSerializer.Deserialize<SyncState>(json, DocumentJson.Options) ?? new SyncState();

    public string ToJson() => JsonSerializer.Serialize(this, DocumentJson.Options);

    public void DropExpiredCheckOuts(DateTimeOffset now) => CheckOuts.RemoveAll(c => c.Expires <= now);

    /// <summary>Whoever else is editing <paramref name="target"/>, or something inside it when it's a container.</summary>
    public CheckOutEntry? HeldByOther(string target, string client) =>
        CheckOuts.Find(c => c.Client != client && (c.Target == target || c.Target.StartsWith(target + "/", StringComparison.Ordinal)));

    public void Record(WriterEntry writer)
    {
        Writers.RemoveAll(w => w.Client == writer.Client);
        Writers.Add(writer);
        if (Writers.Count > DocumentLimits.MaxWriters)
        {
            Writers.RemoveRange(0, Writers.Count - DocumentLimits.MaxWriters);
        }
    }

    /// <summary>Makes room for a new log entry and returns the revision through which older entries can be deleted.</summary>
    public long RecordLogged(long revision, int bytes)
    {
        LogSizes.Add(new LogSize(revision, bytes));
        var total = LogSizes.Sum(l => (long)l.Bytes);
        var removed = 0;
        while (removed < LogSizes.Count - 1 && (LogSizes.Count - removed > DocumentLimits.MaxLogEntries || total > DocumentLimits.MaxLogBytes))
        {
            var oldest = LogSizes[removed++];
            total -= oldest.Bytes;
            LogStart = oldest.Revision;
        }

        LogSizes.RemoveRange(0, removed);
        return LogStart;
    }
}

/// <summary>The last change set a tab got applied, so a retry of it is recognized.</summary>
internal sealed record WriterEntry(string Client, long Sequence, long Revision, IReadOnlyList<DroppedOperation> Dropped);

internal sealed record CheckOutEntry(string Target, string Client, DateTimeOffset Expires, string? By = null);

internal sealed record LogSize(long Revision, int Bytes);

/// <summary>An operation, or some of its cells, that wasn't applied.</summary>
/// <param name="Op">The operation's index in the change set.</param>
/// <param name="Why">One of <see cref="DropReasons"/>.</param>
/// <param name="Items">The indexes within the operation, or null when all of it was dropped.</param>
internal sealed record DroppedOperation(int Op, string Why, IReadOnlyList<int>? Items = null);

internal static class DropReasons
{
    public const string Deleted = "deleted";
    public const string CheckedOut = "checked-out";

    /// <summary>The edit was held back too long and someone else has changed the same place since.</summary>
    public const string Changed = "changed";

    /// <summary>Another operation of the same group was dropped.</summary>
    public const string Group = "group";

    /// <summary>It would make the document larger than it can be, or empty.</summary>
    public const string Limit = "limit";
}
