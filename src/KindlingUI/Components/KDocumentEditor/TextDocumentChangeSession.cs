using KindlingUI.Documents;

namespace KindlingUI;

internal sealed class TextDocumentChangeSession(ChangeRequest request, TextDocument document, DateTimeOffset now)
    : ChangeSession<DocumentOperation>(request, document.History.Sync, document.History.Revision, now)
{
    private readonly List<StoredBlock> _blocks = document.Stored;
    private readonly Dictionary<string, StoredBlock> _byId = document.Stored.ToDictionary(b => b.Block.Id, StringComparer.Ordinal);
    private readonly HashSet<string> _new = new(StringComparer.Ordinal);
    private int _growth;
    private int _lastFound;

    protected override void BeginGroup()
    {
        _new.Clear();
        _growth = 0;
    }

    protected override string? CheckWhole(DocumentOperation operation)
    {
        switch (operation)
        {
            case SetBlock set: return _new.Contains(set.Block.Id) ? null : Problem(set.Block.Id);
            case RemoveBlock remove:
                _growth -= _byId.ContainsKey(remove.Id) || _new.Remove(remove.Id) ? 1 : 0;
                return _byId.ContainsKey(remove.Id) ? Problem(remove.Id) : null;
            case MoveBlock move: return _new.Contains(move.Id) ? null : Problem(move.Id);
            case CheckOutBlock checkOut when !_new.Contains(checkOut.Id): return _byId.ContainsKey(checkOut.Id) ? HeldProblem(checkOut.Id) : DropReasons.Deleted;
            case InsertBlock insert when !_byId.ContainsKey(insert.Block.Id) && _new.Add(insert.Block.Id):
                return _blocks.Count + _growth++ >= TextDocument.MaxBlocks ? DropReasons.Limit : null;
            default: return null;
        }
    }

    protected override void ApplyOne(DocumentOperation operation, int index)
    {
        switch (operation)
        {
            case SetBlock set when Allowed(set.Block.Id, index):
                var changed = _byId[set.Block.Id];
                (changed.Block, changed.Revision, changed.By) = (set.Block, NextRevision, Request.Client);
                Log(set);
                break;
            case InsertBlock insert when !_byId.ContainsKey(insert.Block.Id): Insert(insert, index); break;
            case RemoveBlock remove when _byId.ContainsKey(remove.Id) && Allowed(remove.Id, index):
                _blocks.RemoveAt(IndexOf(remove.Id));
                _byId.Remove(remove.Id);
                State.CheckOuts.RemoveAll(c => c.Target == remove.Id);
                Log(remove);
                break;
            case MoveBlock move when Allowed(move.Id, index): Move(move); break;
            case CheckOutBlock checkOut when !_byId.ContainsKey(checkOut.Id): Drop(index, DropReasons.Deleted); break;
            case CheckOutBlock checkOut: CheckOut(checkOut.Id, index); break;
            case CheckInBlock checkIn: CheckIn(checkIn.Id); break;
        }
    }

    private void Insert(InsertBlock operation, int index)
    {
        if (_blocks.Count >= TextDocument.MaxBlocks)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        var position = PositionAfter(operation.After, operation.At);
        var added = new StoredBlock(operation.Block, NextRevision, Request.Client);
        _blocks.Insert(position, added);
        _byId.Add(operation.Block.Id, added);
        _lastFound = position;
        Log(operation with { At = position });
    }

    // Order is a unit of its own: moving a block doesn't count as changing what it says.
    private void Move(MoveBlock operation)
    {
        var block = _byId[operation.Id];
        _blocks.RemoveAt(IndexOf(operation.Id));
        var position = PositionAfter(operation.After, operation.At);
        _blocks.Insert(position, block);
        Log(operation with { At = position });
    }

    private bool Allowed(string id, int index)
    {
        if (Problem(id) is not { } why)
        {
            return true;
        }

        Drop(index, why);
        return false;
    }

    private string? Problem(string id) => _byId.TryGetValue(id, out var block) ? BlockedBy(id, new ChangedUnit(block.Revision, block.By)) : DropReasons.Deleted;

    private string? HeldProblem(string id) => State.HeldByOther(id, Request.Client) is null ? null : DropReasons.CheckedOut;

    private int PositionAfter(string? after, int fallback) =>
        after is null ? 0 : _byId.ContainsKey(after) ? IndexOf(after) + 1 : Math.Min(fallback, _blocks.Count);

    // An import names the block it has just added each time, so the last place is tried before looking through them all.
    private int IndexOf(string id)
    {
        if (_lastFound >= _blocks.Count || _blocks[_lastFound].Block.Id != id)
        {
            var block = _byId[id];
            _lastFound = _blocks.FindIndex(b => ReferenceEquals(b, block));
        }

        return _lastFound;
    }

    private void Log(DocumentOperation operation) => Applied.Add(operation with { Group = null });
}
