using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>One change to a <see cref="TextDocument"/>. Blocks are named by id, never by position.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(SetBlock), "setBlock")]
[JsonDerivedType(typeof(InsertBlock), "insertBlock")]
[JsonDerivedType(typeof(RemoveBlock), "removeBlock")]
[JsonDerivedType(typeof(MoveBlock), "moveBlock")]
[JsonDerivedType(typeof(CheckOutBlock), "checkout")]
[JsonDerivedType(typeof(CheckInBlock), "checkin")]
public abstract record DocumentOperation : IDocumentOperation
{
    public int? Group { get; init; }

    internal abstract bool IsValid();
}

/// <summary>Replaces a block's whole content.</summary>
public sealed record SetBlock : DocumentOperation
{
    public required DocumentBlock Block { get; init; }

    internal override bool IsValid() => Block.IsValid;
}

public sealed record InsertBlock : DocumentOperation
{
    /// <summary>The block it goes below, or null for the top.</summary>
    public string? After { get; init; }

    /// <summary>The zero-based position to fall back on when <see cref="After"/> has been removed.</summary>
    public int At { get; init; }

    public required DocumentBlock Block { get; init; }

    internal override bool IsValid() => Block.IsValid && At >= 0 && (After is null || DocumentJson.IsId(After));
}

public sealed record RemoveBlock : DocumentOperation
{
    public required string Id { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Id);
}

public sealed record MoveBlock : DocumentOperation
{
    public required string Id { get; init; }

    /// <summary>The block it goes below, or null for the top.</summary>
    public string? After { get; init; }

    public int At { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Id) && At >= 0 && After != Id && (After is null || DocumentJson.IsId(After));
}

/// <summary>Reserves a block for the tab that is editing it.</summary>
public sealed record CheckOutBlock : DocumentOperation
{
    public required string Id { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Id);
}

public sealed record CheckInBlock : DocumentOperation
{
    public required string Id { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Id);
}
