using KindlingUI.Documents;

namespace KindlingUI;

internal sealed class TextDocumentChangeSession(ChangeRequest request, TextDocument document, DateTimeOffset now)
    : ChangeSession<DocumentOperation>(request, document.History.Sync, document.History.Revision, now)
{
    private readonly List<StoredBlock> _blocks = document.Stored;

    protected override string? CheckWhole(DocumentOperation operation, IReadOnlyList<DocumentOperation> operations, int groupStart, int index)
    {
        bool IsNew(string id) => operations.Skip(groupStart).Take(index - groupStart).OfType<InsertBlock>().Any(o => o.Block.Id == id);

        return operation switch
        {
            SetBlock set => IsNew(set.Block.Id) ? null : Problem(set.Block.Id),
            RemoveBlock remove => Find(remove.Id) < 0 ? null : Problem(remove.Id),
            MoveBlock move => IsNew(move.Id) ? null : Problem(move.Id),
            CheckOutBlock checkOut => IsNew(checkOut.Id) ? null : Find(checkOut.Id) < 0 ? DropReasons.Deleted : HeldProblem(checkOut.Id),
            _ => null,
        };
    }

    protected override void ApplyOne(DocumentOperation operation, int index)
    {
        switch (operation)
        {
            case SetBlock set when Allowed(set.Block.Id, index):
                _blocks[Find(set.Block.Id)] = Changed(set.Block);
                Log(set);
                break;
            case InsertBlock insert when Find(insert.Block.Id) < 0: Insert(insert, index); break;
            case RemoveBlock remove when Find(remove.Id) is var at and >= 0 && Allowed(remove.Id, index):
                _blocks.RemoveAt(at);
                State.CheckOuts.RemoveAll(c => c.Target == remove.Id);
                Log(remove);
                break;
            case MoveBlock move when Allowed(move.Id, index): Move(move); break;
            case CheckOutBlock checkOut when Find(checkOut.Id) < 0: Drop(index, DropReasons.Deleted); break;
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
        _blocks.Insert(position, Changed(operation.Block));
        Log(operation with { At = position });
    }

    // Order is a unit of its own: moving a block doesn't count as changing what it says.
    private void Move(MoveBlock operation)
    {
        var block = _blocks[Find(operation.Id)];
        _blocks.Remove(block);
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

    private string? Problem(string id) => Find(id) is var at and >= 0 ? BlockedBy(id, new ChangedUnit(_blocks[at].Revision, _blocks[at].By)) : DropReasons.Deleted;

    private string? HeldProblem(string id) => State.HeldByOther(id, Request.Client) is null ? null : DropReasons.CheckedOut;

    private int PositionAfter(string? after, int fallback) =>
        after is null ? 0 : Find(after) is var anchor and >= 0 ? anchor + 1 : Math.Min(fallback, _blocks.Count);

    private int Find(string id) => _blocks.FindIndex(b => b.Block.Id == id);

    private StoredBlock Changed(DocumentBlock block) => new(block, NextRevision, Request.Client);

    private void Log(DocumentOperation operation) => Applied.Add(operation with { Group = null });
}
