using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>One change to a <see cref="Deck"/>. Slides and elements are named by id, never by position.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(InsertSlide), "insertSlide")]
[JsonDerivedType(typeof(SetSlide), "setSlide")]
[JsonDerivedType(typeof(RemoveSlide), "removeSlide")]
[JsonDerivedType(typeof(MoveSlide), "moveSlide")]
[JsonDerivedType(typeof(InsertElement), "insertElement")]
[JsonDerivedType(typeof(SetElement), "setElement")]
[JsonDerivedType(typeof(RemoveElement), "removeElement")]
[JsonDerivedType(typeof(MoveElement), "moveElement")]
[JsonDerivedType(typeof(CheckOutElement), "checkout")]
[JsonDerivedType(typeof(CheckInElement), "checkin")]
public abstract record DeckOperation : IDocumentOperation
{
    public int? Group { get; init; }

    internal abstract bool IsValid();

    private protected static bool IsPlace(string? after, int at) => at >= 0 && (after is null || DocumentJson.IsId(after));
}

public sealed record InsertSlide : DeckOperation
{
    /// <summary>The slide it goes after, or null for the start.</summary>
    public string? After { get; init; }

    /// <summary>The zero-based position to fall back on when <see cref="After"/> has been removed.</summary>
    public int At { get; init; }

    public required Slide Slide { get; init; }

    internal override bool IsValid() => Slide.IsValid && IsPlace(After, At);
}

/// <summary>Changes a slide's own properties. Those left out stay as they are, and an empty text clears one.</summary>
public sealed record SetSlide : DeckOperation
{
    public required string Slide { get; init; }

    public string? Background { get; init; }

    public string? Notes { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && (Background is not null || Notes is not null)
        && (string.IsNullOrEmpty(Background) || DocumentJson.IsColor(Background)) && (Notes is null || Notes.Length <= DocumentLimits.MaxTextLength);
}

public sealed record RemoveSlide : DeckOperation
{
    public required string Slide { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide);
}

public sealed record MoveSlide : DeckOperation
{
    public required string Slide { get; init; }

    public string? After { get; init; }

    public int At { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && After != Slide && IsPlace(After, At);
}

public sealed record InsertElement : DeckOperation
{
    public required string Slide { get; init; }

    /// <summary>The element it goes in front of, or null for the back.</summary>
    public string? After { get; init; }

    public int At { get; init; }

    public required SlideElement Element { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && Element.IsValid && IsPlace(After, At);
}

/// <summary>Changes some of an element's properties. Those left out stay as they are.</summary>
public sealed record SetElement : DeckOperation
{
    public required string Slide { get; init; }

    public required string Element { get; init; }

    public ElementBox? Box { get; init; }

    /// <summary>The whole text. An empty list clears it.</summary>
    public IReadOnlyList<DocumentBlock>? Text { get; init; }

    public ElementStyle? Style { get; init; }

    public DocumentImage? Image { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && DocumentJson.IsId(Element)
        && (Box ?? Text ?? Style ?? (object?)Image) is not null
        && (Box is null || Box.IsValid) && (Text is null || SlideElement.IsText(Text)) && (Style is null || Style.IsValid) && (Image is null || Image.IsValid);
}

public sealed record RemoveElement : DeckOperation
{
    public required string Slide { get; init; }

    public required string Element { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && DocumentJson.IsId(Element);
}

/// <summary>Changes what is in front of what.</summary>
public sealed record MoveElement : DeckOperation
{
    public required string Slide { get; init; }

    public required string Element { get; init; }

    public string? After { get; init; }

    public int At { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && DocumentJson.IsId(Element) && After != Element && IsPlace(After, At);
}

/// <summary>Reserves an element for the tab that is editing it.</summary>
public sealed record CheckOutElement : DeckOperation
{
    public required string Slide { get; init; }

    public required string Element { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && DocumentJson.IsId(Element);
}

public sealed record CheckInElement : DeckOperation
{
    public required string Slide { get; init; }

    public required string Element { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Slide) && DocumentJson.IsId(Element);
}
