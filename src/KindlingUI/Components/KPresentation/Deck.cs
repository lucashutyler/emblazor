using System.Text.Json;
using System.Text.Json.Serialization;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// A presentation held in one value. Store <see cref="ToArray"/> and, when several people can save at once,
/// <see cref="Revision"/> in a column of its own used as a concurrency token.
/// </summary>
public sealed class Deck
{
    /// <summary>A slide's size. Positions and sizes on it are in these units, whatever size it's shown at.</summary>
    public const int Width = 960;

    /// <inheritdoc cref="Width"/>
    public const int Height = 540;

    internal const int MaxSlides = 500;
    internal const int MaxElements = 200;
    private const string FormatName = "kindling-deck";
    private const int FormatVersion = 1;

    internal List<StoredSlide> Stored { get; private init; } = [];

    internal DocumentHistory History { get; private init; } = new();

    public long Revision => History.Revision;

    public IReadOnlyList<Slide> Slides => Stored.Select(s => s.ToSlide()).ToList();

    /// <summary>Reads what <see cref="ToArray"/> wrote.</summary>
    public static Deck Load(ReadOnlySpan<byte> content)
    {
        StoredDeck stored;
        try
        {
            stored = JsonSerializer.Deserialize<StoredDeck>(content, DocumentJson.Options) ?? throw new DocumentFormatException("The presentation is empty.");
        }
        catch (JsonException ex)
        {
            throw new DocumentFormatException("This isn't a KindlingUI presentation.", ex);
        }

        return stored.Format == FormatName && stored.Version == FormatVersion
            ? new Deck { Stored = stored.Slides, History = stored.History ?? new DocumentHistory() }
            : throw new DocumentFormatException("This isn't a KindlingUI presentation, or it was written by a newer version.");
    }

    public byte[] ToArray() => JsonSerializer.SerializeToUtf8Bytes(
        new StoredDeck { Format = FormatName, Version = FormatVersion, Slides = Stored, History = History }, DocumentJson.Options);

    /// <summary>Adds a slide at the end. Slides, elements and blocks without an id get one.</summary>
    public Deck Add(Slide slide)
    {
        ArgumentNullException.ThrowIfNull(slide);
        var added = slide with
        {
            Id = slide.Id.Length > 0 ? slide.Id : FreeIds("s", Stored.Select(s => s.Id))(Stored.Count + 1),
            Elements = WithIds(slide.Elements, e => e.Id, "e", (element, id) => element with
            {
                Id = id,
                Text = element.Text is null ? null : WithIds(element.Text, b => b.Id, "b", (block, blockId) => block with { Id = blockId }),
            }),
        };
        if (!added.IsValid || Stored.Exists(s => s.Id == added.Id) || Stored.Count >= MaxSlides)
        {
            throw new ArgumentException("The slide's content isn't valid, its id is taken, or the presentation is full.", nameof(slide));
        }

        Stored.Add(StoredSlide.From(added, 0, null));
        return this;
    }

    private static List<T> WithIds<T>(IReadOnlyList<T> items, Func<T, string> idOf, string prefix, Func<T, string, T> withId)
    {
        var free = FreeIds(prefix, items.Select(idOf));
        return items.Select((item, i) => withId(item, idOf(item) is { Length: > 0 } id ? id : free(i + 1))).ToList();
    }

    /// <summary>Gives out the first id from a number on that isn't taken, and takes it.</summary>
    private static Func<int, string> FreeIds(string prefix, IEnumerable<string> existing)
    {
        var taken = existing.ToHashSet(StringComparer.Ordinal);
        return from =>
        {
            while (!taken.Add($"{prefix}{from}"))
            {
                from++;
            }

            return $"{prefix}{from}";
        };
    }

    private sealed record StoredDeck
    {
        public required string Format { get; init; }

        public required int Version { get; init; }

        public required List<StoredSlide> Slides { get; init; }

        public DocumentHistory? History { get; init; }
    }
}

/// <summary>One slide. Its elements are in reading order, which is also back to front.</summary>
public sealed record Slide
{
    /// <summary>Unique in the deck. Leave it out when building one: <see cref="Deck.Add"/> makes one up.</summary>
    public string Id { get; init; } = "";

    /// <summary>A color such as <c>#1e3a8a</c>, or null for the theme's.</summary>
    public string? Background { get; init; }

    /// <summary>What the speaker wants to remember. Everyone who can open the presentation can read it.</summary>
    public string? Notes { get; init; }

    public IReadOnlyList<SlideElement> Elements { get; init; } = [];

    [JsonIgnore]
    internal bool IsValid => DocumentJson.IsId(Id)
        && (Background is null || DocumentJson.IsColor(Background))
        && (Notes is null || Notes.Length <= DocumentLimits.MaxTextLength)
        && Elements.Count <= Deck.MaxElements
        && Elements.All(e => e is { IsValid: true })
        && Elements.Select(e => e.Id).Distinct(StringComparer.Ordinal).Count() == Elements.Count;
}

/// <summary>Something on a slide: text, a shape that can hold text, or an image.</summary>
public sealed record SlideElement
{
    private const int MaxBlocks = 200;

    /// <summary>Unique on its slide. Leave it out when building one: <see cref="Deck.Add"/> makes one up.</summary>
    public string Id { get; init; } = "";

    public ElementKind Kind { get; init; }

    public required ElementBox Box { get; init; }

    /// <summary>What a text element or a shape says: paragraphs, headings, lists and tables, but no images.</summary>
    public IReadOnlyList<DocumentBlock>? Text { get; init; }

    public ElementStyle? Style { get; init; }

    public DocumentImage? Image { get; init; }

    public static SlideElement TextBox(ElementBox box, params IReadOnlyList<DocumentBlock> text) => new() { Box = box, Text = text };

    [JsonIgnore]
    internal bool IsValid => DocumentJson.IsId(Id) && Enum.IsDefined(Kind) && Box.IsValid
        && (Style is null || Style.IsValid)
        && (Kind == ElementKind.Image ? Image is { IsValid: true } && Text is null : Image is null && (Text is null || IsText(Text)));

    internal static bool IsText(IReadOnlyList<DocumentBlock> blocks) =>
        blocks.Count <= MaxBlocks && blocks.All(b => b is { IsValid: true } && b.Kind != BlockKind.Image)
        && blocks.Select(b => b.Id).Distinct(StringComparer.Ordinal).Count() == blocks.Count;
}

public enum ElementKind
{
    Text,
    Shape,
    Image,
}

/// <summary>Where an element is and how large, in slide units, turned clockwise about its middle by degrees.</summary>
public sealed record ElementBox(double X, double Y, double Width, double Height, double Rotation = 0)
{
    [JsonIgnore]
    internal bool IsValid => IsWithin(X, -5000, 5000) && IsWithin(Y, -5000, 5000) && IsWithin(Width, 1, 5000) && IsWithin(Height, 1, 5000) && IsWithin(Rotation, -360, 360);

    private static bool IsWithin(double value, double min, double max) => value >= min && value <= max;
}

/// <summary>How an element looks. Whatever is left out follows the slide.</summary>
public sealed record ElementStyle
{
    /// <summary>In slide units. Headings are larger by a fixed proportion.</summary>
    public double? FontSize { get; init; }

    /// <summary>The text's color.</summary>
    public string? Color { get; init; }

    public BlockAlign? Align { get; init; }

    public VerticalAlign? Vertical { get; init; }

    /// <summary>What outline a shape has.</summary>
    public SlideShape? Shape { get; init; }

    public string? Fill { get; init; }

    public string? Stroke { get; init; }

    public double? StrokeWidth { get; init; }

    [JsonIgnore]
    internal bool IsValid => (FontSize is null || FontSize is >= 4 and <= 400) && (StrokeWidth is null || StrokeWidth is >= 0 and <= 100)
        && IsColor(Color) && IsColor(Fill) && IsColor(Stroke)
        && (Align is null || Enum.IsDefined(Align.Value)) && (Vertical is null || Enum.IsDefined(Vertical.Value)) && (Shape is null || Enum.IsDefined(Shape.Value));

    private static bool IsColor(string? color) => color is null || DocumentJson.IsColor(color);
}

public enum VerticalAlign
{
    Top,
    Middle,
    Bottom,
}

public enum SlideShape
{
    Rectangle,
    Rounded,
    Ellipse,
    Triangle,
    Line,
    Arrow,
}

/// <summary>A slide with the revisions that last changed it and its elements, and the tabs that did.</summary>
internal sealed class StoredSlide
{
    public required string Id { get; init; }

    public string? Background { get; set; }

    public string? Notes { get; set; }

    public required List<StoredElement> Elements { get; init; }

    public long Revision { get; set; }

    public string? By { get; set; }

    public static StoredSlide From(Slide slide, long revision, string? by) => new()
    {
        Id = slide.Id,
        Background = slide.Background,
        Notes = slide.Notes,
        Elements = slide.Elements.Select(e => new StoredElement(e, revision, by)).ToList(),
        Revision = revision,
        By = by,
    };

    public Slide ToSlide() => new() { Id = Id, Background = Background, Notes = Notes, Elements = Elements.Select(e => e.Element).ToList() };
}

internal sealed record StoredElement(SlideElement Element, long Revision = 0, string? By = null);
