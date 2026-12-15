using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>One block of a <see cref="TextDocument"/>: a paragraph, a heading, a list item, an image or a table.</summary>
public sealed record DocumentBlock
{
    internal const int MaxIndent = 8;
    internal const int MaxTableRows = 200;
    internal const int MaxTableColumns = 30;
    private const int MaxRuns = 5000;

    /// <summary>Unique in the document. Leave it out when building one: <see cref="TextDocument.Add"/> makes one up.</summary>
    public string Id { get; init; } = "";

    public BlockKind Kind { get; init; }

    /// <summary>A heading's level from 1 to 6, or how far a list item is indented, from 0.</summary>
    public int? Level { get; init; }

    /// <summary>What kind of list an item belongs to.</summary>
    public BlockList? List { get; init; }

    /// <summary>Whether an item of a <see cref="BlockList.Check"/> list is done.</summary>
    public bool? Checked { get; init; }

    public BlockAlign? Align { get; init; }

    /// <summary>The text, in runs that each have one format.</summary>
    public IReadOnlyList<TextRun>? Text { get; init; }

    public DocumentImage? Image { get; init; }

    public DocumentTable? Table { get; init; }

    public static DocumentBlock Paragraph(string text) => new() { Text = TextRun.Of(text) };

    public static DocumentBlock Heading(int level, string text) => new() { Kind = BlockKind.Heading, Level = level, Text = TextRun.Of(text) };

    public static DocumentBlock ListItem(string text, BlockList list = BlockList.Bullet, int indent = 0) =>
        new() { Kind = BlockKind.ListItem, List = list, Level = indent == 0 ? null : indent, Text = TextRun.Of(text) };

    [JsonIgnore]
    internal bool IsValid => DocumentJson.IsId(Id) && Enum.IsDefined(Kind) && (List is not { } list || Enum.IsDefined(list)) && (Align is not { } align || Enum.IsDefined(align)) && Kind switch
    {
        BlockKind.Image => Image is { IsValid: true } && Text is null && Table is null,
        BlockKind.Table => Table is { IsValid: true } && Text is null && Image is null,
        BlockKind.Divider => Text is null && Table is null && Image is null,
        _ => Image is null && Table is null && (Text is null || AreValid(Text)),
    } && (Kind == BlockKind.Heading ? Level is >= 1 and <= 6 : Level is null or (>= 0 and <= MaxIndent));

    internal static bool AreValid(IReadOnlyList<TextRun> runs) =>
        runs.Count <= MaxRuns && runs.All(r => r is { IsValid: true }) && runs.Sum(r => (long)r.Text.Length) <= DocumentLimits.MaxTextLength;
}

public enum BlockKind
{
    Paragraph,
    Heading,
    ListItem,
    Quote,
    Code,
    Image,
    Table,
    Divider,
}

public enum BlockList
{
    Bullet,
    Numbered,
    Check,
}

public enum BlockAlign
{
    Left,
    Center,
    Right,
}

/// <summary>Text in one format.</summary>
public sealed record TextRun
{
    public required string Text { get; init; }

    public bool? Bold { get; init; }

    public bool? Italic { get; init; }

    public bool? Underline { get; init; }

    public bool? Strike { get; init; }

    public bool? Code { get; init; }

    /// <summary>An http, https, mailto, tel or relative address.</summary>
    public string? Link { get; init; }

    [JsonIgnore]
    internal bool IsValid => Text is { Length: > 0 } && (Link is null || DocumentUrl.IsLink(Link));

    internal static IReadOnlyList<TextRun>? Of(string text) => text.Length == 0 ? null : [new TextRun { Text = text }];
}

public sealed record DocumentImage
{
    /// <summary>Where the image is stored. Documents refer to images and never hold them.</summary>
    public required string Source { get; init; }

    /// <summary>What it shows, for people who can't see it.</summary>
    public string? Alt { get; init; }

    /// <summary>In pixels, or null for its own size.</summary>
    public int? Width { get; init; }

    [JsonIgnore]
    internal bool IsValid => DocumentUrl.IsImage(Source) && (Alt is null || Alt.Length <= 1000) && (Width is null || Width is >= 16 and <= 4000);
}

public sealed record DocumentTable
{
    /// <summary>The cells' text, by row. Every row has the same number of cells.</summary>
    public required IReadOnlyList<IReadOnlyList<IReadOnlyList<TextRun>>> Rows { get; init; }

    /// <summary>Whether the first row holds headings.</summary>
    public bool? Header { get; init; }

    /// <summary>A table of plain text.</summary>
    public static DocumentTable Of(IEnumerable<IEnumerable<string>> rows, bool header = true) => new()
    {
        Header = header ? true : null,
        Rows = rows.Select(row => (IReadOnlyList<IReadOnlyList<TextRun>>)row.Select(text => TextRun.Of(text) ?? []).ToList()).ToList(),
    };

    [JsonIgnore]
    internal bool IsValid => Rows.Count is >= 1 and <= DocumentBlock.MaxTableRows
        && Rows[0] is { Count: >= 1 and <= DocumentBlock.MaxTableColumns }
        && Rows.All(row => row is not null && row.Count == Rows[0].Count && row.All(cell => cell is not null && DocumentBlock.AreValid(cell)))
        && Rows.Sum(row => row.Sum(cell => cell.Sum(run => (long)run.Text.Length))) <= 4 * DocumentLimits.MaxTextLength;
}
