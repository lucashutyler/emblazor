using System.Text.Json;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// A document of paragraphs, headings, lists, images and tables, held in one value. Store <see cref="ToArray"/> and,
/// when several people can save at once, <see cref="Revision"/> in a column of its own used as a concurrency token.
/// </summary>
public sealed class TextDocument
{
    internal const int MaxBlocks = 50_000;
    private const string FormatName = "kindling-document";
    private const int FormatVersion = 1;

    internal List<StoredBlock> Stored { get; private init; } = [];

    // What Add has seen. Blocks also come and go through change sets, so the last one says whether it still holds.
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private StoredBlock? _lastAdded;

    internal DocumentHistory History { get; private init; } = new();

    public long Revision => History.Revision;

    public IReadOnlyList<DocumentBlock> Blocks => Stored.Select(b => b.Block).ToList();

    /// <summary>Reads what <see cref="ToArray"/> wrote.</summary>
    public static TextDocument Load(ReadOnlySpan<byte> content)
    {
        StoredDocument stored;
        try
        {
            stored = JsonSerializer.Deserialize<StoredDocument>(content, DocumentJson.Options) ?? throw new DocumentFormatException("The document is empty.");
        }
        catch (JsonException ex)
        {
            throw new DocumentFormatException("This isn't a KindlingUI document.", ex);
        }

        return stored.Format == FormatName && stored.Version == FormatVersion
            ? new TextDocument { Stored = stored.Blocks, History = stored.History ?? new DocumentHistory() }
            : throw new DocumentFormatException("This isn't a KindlingUI document, or it was written by a newer version.");
    }

    public byte[] ToArray() => JsonSerializer.SerializeToUtf8Bytes(
        new StoredDocument { Format = FormatName, Version = FormatVersion, Blocks = Stored, History = History }, DocumentJson.Options);

    /// <summary>Adds a block at the end.</summary>
    public TextDocument Add(DocumentBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (_ids.Count != Stored.Count || !ReferenceEquals(_lastAdded, Stored.LastOrDefault()))
        {
            _ids.Clear();
            _ids.UnionWith(Stored.Select(b => b.Block.Id));
        }

        var added = block.Id.Length > 0 ? block : block with { Id = Enumerable.Range(Stored.Count + 1, int.MaxValue - Stored.Count - 1).Select(i => $"b{i}").First(id => !_ids.Contains(id)) };
        if (!added.IsValid || !_ids.Add(added.Id))
        {
            throw new ArgumentException("The block's content isn't valid for its kind, its text is too long, or its id is taken.", nameof(block));
        }

        _lastAdded = new StoredBlock(added);
        Stored.Add(_lastAdded);
        return this;
    }

    private sealed record StoredDocument
    {
        public required string Format { get; init; }

        public required int Version { get; init; }

        public required List<StoredBlock> Blocks { get; init; }

        public DocumentHistory? History { get; init; }
    }
}

/// <summary>A block with the revision that last changed it and the tab that did.</summary>
internal sealed class StoredBlock(DocumentBlock block, long revision = 0, string? by = null)
{
    public DocumentBlock Block { get; set; } = block;

    public long Revision { get; set; } = revision;

    public string? By { get; set; } = by;
}

/// <summary>
/// One change set from a <see cref="KDocumentEditor"/>. Call <see cref="ApplyTo"/> and store the document, or
/// <see cref="Reject"/> it. A handler that does neither fails the save.
/// </summary>
public sealed class TextDocumentChanges
{
    private readonly ChangeRequest _request;
    private readonly TimeProvider _time;

    internal TextDocumentChanges(string documentId, IReadOnlyList<DocumentOperation> operations, ChangeRequest request, TimeProvider time)
    {
        DocumentId = documentId;
        Operations = operations;
        _request = request;
        _time = time;
    }

    public string DocumentId { get; }

    /// <summary>What was changed, for auditing or refusing. Not every operation is necessarily kept.</summary>
    public IReadOnlyList<DocumentOperation> Operations { get; }

    internal SyncAnswer? Answer { get; private set; }

    internal string? Rejection { get; private set; }

    /// <summary>Refuses the change set. The editor stops saving and shows the message.</summary>
    public void Reject(string message) => Rejection = message;

    /// <summary>Applies the change set to the document. Returns false when there is nothing to store.</summary>
    public bool ApplyTo(TextDocument document)
    {
        var now = _time.GetUtcNow();
        (Answer, var stored) = document.History.Apply(_request, Operations, now, () => new TextDocumentChangeSession(_request, document, now));
        return stored;
    }
}
