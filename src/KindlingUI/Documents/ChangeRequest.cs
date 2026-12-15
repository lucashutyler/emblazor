using System.Globalization;
using System.Text.Json;
using KindlingUI.Actions;

namespace KindlingUI.Documents;

/// <summary>The fields of a <c>save</c> action that aren't its operations.</summary>
internal sealed record ChangeRequest(string Client, long Sequence, long Since, long From, bool Guarded, string? EditorName)
{
    public const string DocumentField = "k.doc";
    public const string ClientField = "k.client";
    public const string SinceField = "k.since";
    public const string OperationsField = "k.ops";

    public static ChangeRequest Parse(KindlingAction action, string? editorName)
    {
        var client = ParseClient(action);
        var sequence = ParseNumber(action, "k.seq");
        if (sequence < 1)
        {
            throw new DocumentFormatException("The change set's number isn't valid.");
        }

        return new ChangeRequest(client, sequence, ParseNumber(action, SinceField), ParseNumber(action, "k.from"), action.Single("k.guard") == "1", editorName);
    }

    public static string ParseClient(KindlingAction action) =>
        action.Single(ClientField) is { } client && DocumentJson.IsId(client) ? client : throw new DocumentFormatException("The client id isn't valid.");

    public static long ParseNumber(KindlingAction action, string field) =>
        long.TryParse(action.Single(field), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new DocumentFormatException($"The field {field} isn't a number.");

    /// <summary>The posted operations, refused by size before they are parsed.</summary>
    public static async Task<IReadOnlyList<TOperation>> ReadOperationsAsync<TOperation>(KindlingAction action, Func<TOperation, bool> isValid, CancellationToken cancellationToken)
    {
        if (action.Form.Files[OperationsField] is not { } file)
        {
            throw new DocumentFormatException("The change set has no operations.");
        }

        if (file.Length > DocumentLimits.MaxChangeSetBytes)
        {
            throw new DocumentFormatException("The change set is too large.");
        }

        var content = new byte[file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content, cancellationToken);
        return ParseOperations(content, isValid);
    }

    public static IReadOnlyList<TOperation> ParseOperations<TOperation>(ReadOnlySpan<byte> json, Func<TOperation, bool> isValid)
    {
        List<TOperation>? operations;
        try
        {
            operations = JsonSerializer.Deserialize<List<TOperation>>(json, DocumentJson.Options);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new DocumentFormatException("The change set isn't valid.", ex);
        }

        return operations is { Count: > 0 and <= DocumentLimits.MaxOperations } && operations.TrueForAll(o => o is not null && isValid(o))
            ? operations
            : throw new DocumentFormatException("The change set isn't valid.");
    }
}

/// <summary>The <c>data</c> of a save or a sync.</summary>
internal sealed record SyncAnswer
{
    public long? Seq { get; init; }

    /// <summary>The document's revision now. The tab has every change up to it once it has applied <see cref="Changes"/>.</summary>
    public long Revision { get; init; }

    /// <summary>The revision the saved change set got, which for a repeated one is older than <see cref="Revision"/>.</summary>
    public long? Saved { get; init; }

    public IReadOnlyList<DroppedOperation>? Dropped { get; init; }

    public IReadOnlyList<LoggedChange>? Changes { get; init; }

    public IReadOnlyList<CheckOutView> Checkouts { get; init; } = [];

    /// <summary>The tab is further behind than the log goes, so it has to read what it shows again.</summary>
    public bool? Reload { get; init; }

    public static IReadOnlyList<CheckOutView> View(SyncState state, string client, DateTimeOffset now) =>
        state.CheckOuts.Where(c => c.Expires > now).Select(c => new CheckOutView(c.Target, c.By, c.Client == client ? true : null)).ToList();
}

internal sealed record CheckOutView(string Target, string? By, bool? Mine);

/// <summary>
/// One change set as other tabs receive it: its operations, or what it touched when they were too large to keep.
/// </summary>
internal sealed record LoggedChange(long Revision, JsonElement? Ops, JsonElement? Touched)
{
    public static LoggedChange From(WorkbookLogEntry entry) => From(entry.Revision, entry.Content);

    public static LoggedChange From(long revision, string content)
    {
        using var document = JsonDocument.Parse(content);
        return new LoggedChange(revision, Part(document, "ops"), Part(document, "touched"));
    }

    private static JsonElement? Part(JsonDocument document, string name) =>
        document.RootElement.TryGetProperty(name, out var value) ? value.Clone() : null;
}
