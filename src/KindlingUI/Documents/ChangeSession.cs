namespace KindlingUI.Documents;

/// <summary>Something an operation acts on, with what the guard and check-outs need to know about it.</summary>
internal sealed record ChangedUnit(long Revision, string? Client);

/// <summary>
/// The rules every tool shares for applying a change set (ADR 0013): a duplicate changes nothing, a guarded set leaves
/// alone what others changed since, nobody changes what someone else has checked out, and a group applies whole or not
/// at all. A tool supplies how its operations are checked and applied.
/// </summary>
internal abstract class ChangeSession<TOperation>(ChangeRequest request, SyncState state, long revision, DateTimeOffset now)
    where TOperation : class, IDocumentOperation
{
    private readonly List<DroppedOperation> _dropped = [];

    protected ChangeRequest Request { get; } = request;

    protected SyncState State { get; } = state;

    protected DateTimeOffset Now { get; } = now;

    /// <summary>The revision this change set gets.</summary>
    public long NextRevision { get; } = revision + 1;

    public bool IsGuarded { get; private set; }

    public IReadOnlyList<DroppedOperation> Dropped => _dropped;

    /// <summary>What was applied, in order, as other tabs should see it.</summary>
    public List<TOperation> Applied { get; } = [];

    public WriterEntry? FindDuplicate() =>
        State.Writers.Find(w => w.Client == Request.Client) is { } writer && writer.Sequence >= Request.Sequence ? writer : null;

    public void Run(IReadOnlyList<TOperation> operations)
    {
        State.DropExpiredCheckOuts(Now);

        // A tab that has saved before but isn't in the list was pushed out of it, so this may be a retry.
        IsGuarded = Request.Guarded || (Request.Sequence > 1 && State.Writers.TrueForAll(w => w.Client != Request.Client));

        for (var start = 0; start < operations.Count;)
        {
            var end = start + 1;
            while (operations[start].Group is { } group && end < operations.Count && operations[end].Group == group)
            {
                end++;
            }

            RunGroup(operations, start, end);
            start = end;
        }

        State.Record(new WriterEntry(Request.Client, Request.Sequence, NextRevision, Summarize(_dropped)));
    }

    private void RunGroup(IReadOnlyList<TOperation> operations, int start, int end)
    {
        var isGroup = operations[start].Group is not null;
        if (isGroup)
        {
            BeginGroup();
            var reasons = Enumerable.Range(start, end - start).Select(i => (Index: i, Why: CheckWhole(operations[i]))).ToList();
            if (reasons.Any(r => r.Why is not null))
            {
                _dropped.AddRange(reasons.Select(r => new DroppedOperation(r.Index, r.Why ?? DropReasons.Group)));
                return;
            }
        }

        for (var i = start; i < end; i++)
        {
            ApplyOne(operations[i], i);
        }
    }

    protected void Drop(int index, string why, IReadOnlyList<int>? items = null) => _dropped.Add(new DroppedOperation(index, why, items));

    /// <summary>Forgets what the members of the group before would have created.</summary>
    protected abstract void BeginGroup();

    /// <summary>
    /// Why this member of a group can't be applied in full, or null. It is called for each member in order. Earlier
    /// ones haven't been applied yet, so what they create or remove has to be kept track of.
    /// </summary>
    protected abstract string? CheckWhole(TOperation operation);

    /// <summary>Applies an operation, or the part of it that can be, and reports the rest with <see cref="Drop"/>.</summary>
    protected abstract void ApplyOne(TOperation operation, int index);

    protected string? BlockedBy(string target, ChangedUnit? unit)
    {
        if (State.HeldByOther(target, Request.Client) is not null)
        {
            return DropReasons.CheckedOut;
        }

        return unit is null ? null : GuardReason(unit);
    }

    /// <summary>
    /// For changes to something that has no revision of its own, such as a column: a held-back change is kept only if
    /// nobody else has saved anything since.
    /// </summary>
    protected string? GuardWholeDocument() =>
        IsGuarded && State.Writers.Exists(w => w.Client != Request.Client && w.Revision > Request.From) ? DropReasons.Changed : null;

    protected string? GuardReason(ChangedUnit unit) =>
        IsGuarded && unit.Revision > Request.From && unit.Client != Request.Client ? DropReasons.Changed : null;

    protected void CheckOut(string target, int index)
    {
        if (State.CheckOuts.Exists(c => c.Target == target && c.Client != Request.Client))
        {
            Drop(index, DropReasons.CheckedOut);
            return;
        }

        State.CheckOuts.RemoveAll(c => c.Target == target);
        State.CheckOuts.Add(new CheckOutEntry(target, Request.Client, Now + DocumentLimits.CheckOutLease, Request.EditorName));
    }

    protected void CheckIn(string target) => State.CheckOuts.RemoveAll(c => c.Target == target && c.Client == Request.Client);

    // The list is stored with the document, so a huge paste that was dropped mustn't bloat it.
    private static IReadOnlyList<DroppedOperation> Summarize(List<DroppedOperation> dropped) =>
        dropped.Take(DocumentLimits.MaxReportedDrops)
            .Select(d => d.Items is { Count: > DocumentLimits.MaxReportedDrops } ? d with { Items = d.Items.Take(DocumentLimits.MaxReportedDrops).ToList() } : d)
            .ToList();
}

/// <summary>One change to a document, addressed by ids. Operations with the same <see cref="Group"/> apply together or not at all.</summary>
public interface IDocumentOperation
{
    int? Group { get; }
}
