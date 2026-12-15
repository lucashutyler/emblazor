using System.Text.Json;
using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>One change to a <see cref="Workbook"/>. Rows, columns and sheets are named by id, never by position.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "op")]
[JsonDerivedType(typeof(SetCells), "cells")]
[JsonDerivedType(typeof(SetResults), "results")]
[JsonDerivedType(typeof(FormatCells), "format")]
[JsonDerivedType(typeof(InsertRows), "insertRows")]
[JsonDerivedType(typeof(DeleteRows), "deleteRows")]
[JsonDerivedType(typeof(InsertColumns), "insertCols")]
[JsonDerivedType(typeof(DeleteColumns), "deleteCols")]
[JsonDerivedType(typeof(ResizeRow), "rowSize")]
[JsonDerivedType(typeof(ResizeColumn), "colSize")]
[JsonDerivedType(typeof(FreezePanes), "freeze")]
[JsonDerivedType(typeof(InsertSheet), "insertSheet")]
[JsonDerivedType(typeof(RenameSheet), "renameSheet")]
[JsonDerivedType(typeof(DeleteSheet), "deleteSheet")]
[JsonDerivedType(typeof(CheckOutCell), "checkout")]
[JsonDerivedType(typeof(CheckInCell), "checkin")]
public abstract record SheetOperation : IDocumentOperation
{
    public required string Sheet { get; init; }

    public int? Group { get; init; }

    internal abstract bool IsValid();

    private protected static bool AreIds(IReadOnlyList<string> ids, int max) =>
        ids.Count > 0 && ids.Count <= max && ids.All(DocumentJson.IsId) && ids.Distinct(StringComparer.Ordinal).Count() == ids.Count;
}

/// <summary>Replaces cells' content. A cell without a format keeps the one it has.</summary>
public sealed record SetCells : SheetOperation
{
    public required IReadOnlyList<CellEdit> Cells { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && Cells.Count > 0 && Cells.All(c => c is not null && DocumentJson.IsId(c.Row) && DocumentJson.IsId(c.Column));
}

/// <summary>
/// Stores formulas' recalculated results. Each applies only while its cell still holds the same formula, so a late
/// result never replaces what someone typed, and skipping one isn't reported.
/// </summary>
public sealed record SetResults : SheetOperation
{
    public required IReadOnlyList<CellEdit> Cells { get; init; }

    internal override bool IsValid() =>
        DocumentJson.IsId(Sheet) && Cells.Count > 0 && Cells.All(c => c is not null && DocumentJson.IsId(c.Row) && DocumentJson.IsId(c.Column) && c.Cell is { Formula: not null, Format: null });
}

/// <summary>A cell and its new content, as <c>["row","column",value]</c>.</summary>
[JsonConverter(typeof(CellEditConverter))]
public sealed record CellEdit(string Row, string Column, SheetCell Cell);

/// <summary>Replaces cells' format. A null <see cref="Format"/> clears it.</summary>
public sealed record FormatCells : SheetOperation
{
    /// <summary>Pairs of a row id and a column id.</summary>
    public required IReadOnlyList<string[]> Cells { get; init; }

    public SheetCellFormat? Format { get; init; }

    internal override bool IsValid() =>
        DocumentJson.IsId(Sheet) && Cells.Count > 0 && Cells.All(c => c is { Length: 2 } && DocumentJson.IsId(c[0]) && DocumentJson.IsId(c[1])) && Format is null or { IsValid: true };
}

public sealed record InsertRows : SheetOperation
{
    /// <summary>The row they go below, or null for the top.</summary>
    public string? After { get; init; }

    /// <summary>The zero-based position to fall back on when <see cref="After"/> has been deleted.</summary>
    public long At { get; init; }

    /// <summary>Ids for the new rows.</summary>
    public required IReadOnlyList<string> Rows { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && At >= 0 && (After is null || DocumentJson.IsId(After)) && AreIds(Rows, 10_000);
}

public sealed record DeleteRows : SheetOperation
{
    public required IReadOnlyList<string> Rows { get; init; }

    /// <summary>Where each row was. The server works it out; what a browser sends is ignored.</summary>
    public IReadOnlyList<long>? At { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && AreIds(Rows, 10_000);
}

public sealed record InsertColumns : SheetOperation
{
    public string? After { get; init; }

    public int At { get; init; }

    public required IReadOnlyList<string> Columns { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && At >= 0 && (After is null || DocumentJson.IsId(After)) && AreIds(Columns, Workbook.MaxColumns);
}

public sealed record DeleteColumns : SheetOperation
{
    public required IReadOnlyList<string> Columns { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && AreIds(Columns, Workbook.MaxColumns);
}

public sealed record ResizeRow : SheetOperation
{
    public required string Row { get; init; }

    /// <summary>In pixels, or null for the default.</summary>
    public int? Size { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && DocumentJson.IsId(Row) && Size is null or (>= 8 and <= 1000);
}

public sealed record ResizeColumn : SheetOperation
{
    public required string Column { get; init; }

    public int? Size { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && DocumentJson.IsId(Column) && Size is null or (>= 16 and <= 2000);
}

/// <summary>How many rows and columns stay in view while the rest scrolls.</summary>
public sealed record FreezePanes : SheetOperation
{
    public int Rows { get; init; }

    public int Columns { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && Rows is >= 0 and <= 20 && Columns is >= 0 and <= 20;
}

public sealed record InsertSheet : SheetOperation
{
    public required string Name { get; init; }

    /// <summary>The sheet it goes after, or null for the end.</summary>
    public string? After { get; init; }

    /// <summary>Ids for its columns.</summary>
    public required IReadOnlyList<string> Columns { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && Workbook.IsSheetName(Name) && (After is null || DocumentJson.IsId(After)) && AreIds(Columns, Workbook.MaxColumns);
}

public sealed record RenameSheet : SheetOperation
{
    public required string Name { get; init; }

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && Workbook.IsSheetName(Name);
}

public sealed record DeleteSheet : SheetOperation
{
    internal override bool IsValid() => DocumentJson.IsId(Sheet);
}

/// <summary>Reserves a cell for the tab that is editing it.</summary>
public sealed record CheckOutCell : SheetOperation
{
    public required string Row { get; init; }

    public required string Column { get; init; }

    internal string Target => Workbook.CellTarget(Sheet, Row, Column);

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && DocumentJson.IsId(Row) && DocumentJson.IsId(Column);
}

public sealed record CheckInCell : SheetOperation
{
    public required string Row { get; init; }

    public required string Column { get; init; }

    internal string Target => Workbook.CellTarget(Sheet, Row, Column);

    internal override bool IsValid() => DocumentJson.IsId(Sheet) && DocumentJson.IsId(Row) && DocumentJson.IsId(Column);
}

internal sealed class CellEditConverter : JsonConverter<CellEdit>
{
    public override CellEdit Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("Expected [row, column, value].");
        }

        var row = ReadId(ref reader);
        var column = ReadId(ref reader);
        reader.Read();
        var cell = JsonSerializer.Deserialize<SheetCell>(ref reader, options)!;
        reader.Read();
        return reader.TokenType == JsonTokenType.EndArray ? new CellEdit(row, column, cell) : throw new JsonException("Expected [row, column, value].");
    }

    public override void Write(Utf8JsonWriter writer, CellEdit value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        writer.WriteStringValue(value.Row);
        writer.WriteStringValue(value.Column);
        JsonSerializer.Serialize(writer, value.Cell, options);
        writer.WriteEndArray();
    }

    private static string ReadId(ref Utf8JsonReader reader) =>
        reader.Read() && reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException("Expected an id.");
}
