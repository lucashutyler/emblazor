using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// One change set from a <see cref="KPresentation"/>. Call <see cref="ApplyTo"/> and store the deck, or
/// <see cref="Reject"/> it. A handler that does neither fails the save.
/// </summary>
public sealed class DeckChanges
{
    private readonly ChangeRequest _request;
    private readonly TimeProvider _time;

    internal DeckChanges(string documentId, IReadOnlyList<DeckOperation> operations, ChangeRequest request, TimeProvider time)
    {
        DocumentId = documentId;
        Operations = operations;
        _request = request;
        _time = time;
    }

    public string DocumentId { get; }

    /// <summary>What was changed, for auditing or refusing. Not every operation is necessarily kept.</summary>
    public IReadOnlyList<DeckOperation> Operations { get; }

    internal SyncAnswer? Answer { get; private set; }

    internal string? Rejection { get; private set; }

    /// <summary>Refuses the change set. The editor stops saving and shows the message.</summary>
    public void Reject(string message) => Rejection = message;

    /// <summary>Applies the change set to the deck. Returns false when there is nothing to store.</summary>
    public bool ApplyTo(Deck deck)
    {
        var now = _time.GetUtcNow();
        (Answer, var stored) = deck.History.Apply(_request, Operations, now, () => new DeckChangeSession(_request, deck, now));
        return stored;
    }
}

internal sealed class DeckChangeSession(ChangeRequest request, Deck deck, DateTimeOffset now)
    : ChangeSession<DeckOperation>(request, deck.History.Sync, deck.History.Revision, now)
{
    private readonly List<StoredSlide> _slides = deck.Stored;
    private readonly HashSet<string> _newSlides = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Slide, string Element), SlideElement> _newElements = [];
    private readonly Dictionary<string, int> _elementGrowth = new(StringComparer.Ordinal);
    private int _slideGrowth;

    public static string Target(string slide, string element) => $"{slide}/{element}";

    protected override void BeginGroup()
    {
        _newSlides.Clear();
        _newElements.Clear();
        _elementGrowth.Clear();
        _slideGrowth = 0;
    }

    protected override string? CheckWhole(DeckOperation operation)
    {
        bool IsNew(string slide, string element) => _newElements.ContainsKey((slide, element));

        switch (operation)
        {
            case InsertSlide insert when FindSlide(insert.Slide.Id) is null && _newSlides.Add(insert.Slide.Id):
                foreach (var element in insert.Slide.Elements)
                {
                    _newElements[(insert.Slide.Id, element.Id)] = element;
                }

                _elementGrowth[insert.Slide.Id] = insert.Slide.Elements.Count;
                return _slides.Count + _slideGrowth++ >= Deck.MaxSlides ? DropReasons.Limit : null;
            case InsertElement insert:
                var into = FindSlide(insert.Slide);
                if (into is null && !_newSlides.Contains(insert.Slide))
                {
                    return DropReasons.Deleted;
                }

                if (FindElement(insert.Slide, insert.Element.Id) is not null || !_newElements.TryAdd((insert.Slide, insert.Element.Id), insert.Element))
                {
                    return null;
                }

                var growth = _elementGrowth.GetValueOrDefault(insert.Slide);
                _elementGrowth[insert.Slide] = growth + 1;
                return (into?.Elements.Count ?? 0) + growth >= Deck.MaxElements ? DropReasons.Limit : null;
            case SetSlide set: return _newSlides.Contains(set.Slide) ? null : SlideGuard(set.Slide);
            case RemoveSlide remove when FindSlide(remove.Slide) is not null:
                _slideGrowth--;
                return SlideProblem(remove.Slide);
            case MoveSlide move: return _newSlides.Contains(move.Slide) || FindSlide(move.Slide) is not null ? null : DropReasons.Deleted;
            case SetElement set:
                return IsNew(set.Slide, set.Element) ? Merge(_newElements[(set.Slide, set.Element)], set).IsValid ? null : DropReasons.Limit
                    : ElementProblem(set.Slide, set.Element) ?? (Merge(FindElement(set.Slide, set.Element)!.Element, set).IsValid ? null : DropReasons.Limit);
            case RemoveElement remove when FindElement(remove.Slide, remove.Element) is not null:
                _elementGrowth[remove.Slide] = _elementGrowth.GetValueOrDefault(remove.Slide) - 1;
                return ElementProblem(remove.Slide, remove.Element);
            case MoveElement move: return IsNew(move.Slide, move.Element) || FindElement(move.Slide, move.Element) is not null ? null : DropReasons.Deleted;
            case CheckOutElement checkOut when !IsNew(checkOut.Slide, checkOut.Element):
                return FindElement(checkOut.Slide, checkOut.Element) is null ? DropReasons.Deleted
                    : State.HeldByOther(Target(checkOut.Slide, checkOut.Element), Request.Client) is null ? null : DropReasons.CheckedOut;
            default: return null;
        }
    }

    protected override void ApplyOne(DeckOperation operation, int index)
    {
        switch (operation)
        {
            case InsertSlide insert when FindSlide(insert.Slide.Id) is null: Insert(insert, index); break;
            case SetSlide set when Allowed(SlideGuard(set.Slide), index):
                var slide = FindSlide(set.Slide)!;
                slide.Background = Changed(set.Background, slide.Background);
                slide.Notes = Changed(set.Notes, slide.Notes);
                (slide.Revision, slide.By) = (NextRevision, Request.Client);
                Log(set);
                break;
            case RemoveSlide remove when FindSlide(remove.Slide) is { } gone && Allowed(SlideProblem(remove.Slide), index):
                _slides.Remove(gone);
                State.CheckOuts.RemoveAll(c => c.Target.StartsWith(remove.Slide + "/", StringComparison.Ordinal));
                Log(remove);
                break;
            case MoveSlide move when FindSlide(move.Slide) is { } moved:
                _slides.Remove(moved);
                var to = PositionAfter(_slides, s => s.Id, move.After, move.At);
                _slides.Insert(to, moved);
                Log(move with { At = to });
                break;
            case InsertElement insert when FindSlide(insert.Slide) is { } into: Insert(insert, into, index); break;
            case SetElement set when Allowed(ElementProblem(set.Slide, set.Element), index): Set(set, index); break;
            case RemoveElement remove when FindElement(remove.Slide, remove.Element) is { } element && Allowed(ElementProblem(remove.Slide, remove.Element), index):
                FindSlide(remove.Slide)!.Elements.Remove(element);
                CheckIn(Target(remove.Slide, remove.Element));
                Log(remove);
                break;
            case MoveElement move when FindElement(move.Slide, move.Element) is { } element:
                var elements = FindSlide(move.Slide)!.Elements;
                elements.Remove(element);
                var place = PositionAfter(elements, e => e.Element.Id, move.After, move.At);
                elements.Insert(place, element);
                Log(move with { At = place });
                break;
            case CheckOutElement checkOut when FindElement(checkOut.Slide, checkOut.Element) is not null: CheckOut(Target(checkOut.Slide, checkOut.Element), index); break;
            case CheckInElement checkIn: CheckIn(Target(checkIn.Slide, checkIn.Element)); break;
            case MoveSlide or InsertElement or MoveElement or CheckOutElement: Drop(index, DropReasons.Deleted); break;
        }
    }

    private void Insert(InsertSlide operation, int index)
    {
        if (_slides.Count >= Deck.MaxSlides)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        var position = PositionAfter(_slides, s => s.Id, operation.After, operation.At);
        _slides.Insert(position, StoredSlide.From(operation.Slide, NextRevision, Request.Client));
        Log(operation with { At = position });
    }

    private void Insert(InsertElement operation, StoredSlide slide, int index)
    {
        if (slide.Elements.Exists(e => e.Element.Id == operation.Element.Id))
        {
            return;
        }

        if (slide.Elements.Count >= Deck.MaxElements)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        var position = PositionAfter(slide.Elements, e => e.Element.Id, operation.After, operation.At);
        slide.Elements.Insert(position, new StoredElement(operation.Element, NextRevision, Request.Client));
        Log(operation with { At = position });
    }

    private void Set(SetElement operation, int index)
    {
        var elements = FindSlide(operation.Slide)!.Elements;
        var at = elements.FindIndex(e => e.Element.Id == operation.Element);
        var changed = Merge(elements[at].Element, operation);

        // Text for an image, or the other way round: each is valid by itself, but not on this element.
        if (!changed.IsValid)
        {
            Drop(index, DropReasons.Limit);
            return;
        }

        elements[at] = new StoredElement(changed, NextRevision, Request.Client);
        Log(operation);
    }

    private static SlideElement Merge(SlideElement element, SetElement operation) => element with
    {
        Box = operation.Box ?? element.Box,
        Text = operation.Text is null ? element.Text : operation.Text.Count == 0 ? null : operation.Text,
        Style = operation.Style ?? element.Style,
        Image = operation.Image ?? element.Image,
    };

    private static string? Changed(string? posted, string? current) => posted is null ? current : posted.Length == 0 ? null : posted;

    private bool Allowed(string? why, int index)
    {
        if (why is null)
        {
            return true;
        }

        Drop(index, why);
        return false;
    }

    private string? SlideGuard(string id) => FindSlide(id) is { } slide ? GuardReason(new ChangedUnit(slide.Revision, slide.By)) : DropReasons.Deleted;

    // Removing a slide takes its elements with it, so what others did to any of them counts.
    private string? SlideProblem(string id) => State.HeldByOther(id, Request.Client) is not null ? DropReasons.CheckedOut
        : SlideGuard(id) ?? FindSlide(id)!.Elements.Select(e => GuardReason(new ChangedUnit(e.Revision, e.By))).FirstOrDefault(why => why is not null);

    private string? ElementProblem(string slide, string element) =>
        FindElement(slide, element) is { } found ? BlockedBy(Target(slide, element), new ChangedUnit(found.Revision, found.By)) : DropReasons.Deleted;

    private static int PositionAfter<T>(List<T> items, Func<T, string> idOf, string? after, int fallback) =>
        after is null ? 0 : items.FindIndex(i => idOf(i) == after) is var anchor and >= 0 ? anchor + 1 : Math.Min(fallback, items.Count);

    private StoredSlide? FindSlide(string id) => _slides.Find(s => s.Id == id);

    private StoredElement? FindElement(string slide, string element) => FindSlide(slide)?.Elements.Find(e => e.Element.Id == element);

    private void Log(DeckOperation operation) => Applied.Add(operation with { Group = null });
}
