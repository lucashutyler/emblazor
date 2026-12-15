using KindlingUI.Actions;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>What the tools whose documents are loaded and stored whole share.</summary>
public abstract class WholeDocumentToolBase<TDocument> : DocumentToolBase
    where TDocument : class
{
    /// <summary>Opens the document. Called to render the page and for every read, but not for a save.</summary>
    [Parameter, EditorRequired] public Func<CancellationToken, Task<TDocument>> DocumentProvider { get; set; } = default!;

    /// <summary>
    /// Receives an image someone chose, dropped or pasted. Store it and call <see cref="ImageUpload.Accept"/> with the
    /// address to show it from. Without it, images can't be added.
    /// </summary>
    [Parameter] public EventCallback<ImageUpload> OnImageUpload { get; set; }

    /// <summary>The largest image accepted, in bytes.</summary>
    [Parameter] public long MaxImageSize { get; set; } = 10 * 1024 * 1024;

    private protected TDocument? Document { get; private set; }

    private protected bool CanUploadImages => CanSave && OnImageUpload.HasDelegate;

    private protected EditorStrings Text => Strings.Editors;

    private protected abstract DocumentHistory HistoryOf(TDocument document);

    /// <summary>The document as the browser gets it, with its revision.</summary>
    private protected abstract object ContentOf(TDocument document);

    protected override async Task OnParametersSetAsync()
    {
        if (!IsActionRequest)
        {
            Document = await DocumentProvider(Aborted);
        }
    }

    /// <summary>The document as text to embed in the page, or null when it's so long that the browser asks for it separately.</summary>
    private protected string? EmbeddedContent()
    {
        var json = ToJson(ContentOf(Document!));
        return json.Length <= DocumentLimits.MaxEmbeddedBytes || IsStaticPreview ? json : null;
    }

    private protected override async Task ReadAsync(KindlingAction action)
    {
        if (action.Type == "image")
        {
            await ReceiveImageAsync(action);
            return;
        }

        var client = ChangeRequest.ParseClient(action);
        var since = ChangeRequest.ParseNumber(action, ChangeRequest.SinceField);
        if (action.Type is not ("sync" or "load"))
        {
            throw new BadRequestException("Unknown document action.");
        }

        var document = await DocumentProvider(Aborted);
        var history = HistoryOf(document);
        var changes = action.Type == "load" ? [] : history.ChangesSince(client, since);
        Answer(new LoadAnswer
        {
            Revision = history.Revision,
            Changes = changes,
            Reload = changes is null ? true : null,
            Checkouts = SyncAnswer.View(history.Sync, client, Now),
            Content = action.Type == "load" ? ContentOf(document) : null,
        });
    }

    private async Task ReceiveImageAsync(KindlingAction action)
    {
        if (!CanUploadImages || action.Form.Files.GetFiles("k.image") is not [var file])
        {
            throw new BadRequestException("This document doesn't take images.");
        }

        var errors = FileRules.Check([file], ImageUpload.Types, MaxImageSize, 1, Strings);
        var upload = new ImageUpload(DocumentId, file);
        if (errors.Count == 0)
        {
            await OnImageUpload.InvokeAsync(upload);
        }

        var error = errors.Count > 0 ? string.Join(" ", errors) : upload.Error;
        if (error is not null)
        {
            Kindling.SetResult(ActionResponse.Failure(StatusCodes.Status422UnprocessableEntity, error));
            return;
        }

        Answer(new { Source = upload.Source ?? throw new InvalidOperationException("OnImageUpload must call Accept or Reject on the image it receives.") });
    }

    private sealed record LoadAnswer
    {
        public long Revision { get; init; }

        public IReadOnlyList<LoggedChange>? Changes { get; init; }

        public IReadOnlyList<CheckOutView>? Checkouts { get; init; }

        public bool? Reload { get; init; }

        public object? Content { get; init; }
    }
}

/// <summary>An image for a document. Store it and <see cref="Accept"/> it, or <see cref="Reject"/> it.</summary>
public sealed class ImageUpload
{
    // Not SVG: it's a document that can carry scripts, and it would be served from the consumer's own address.
    internal const string Types = "image/png,image/jpeg,image/gif,image/webp,image/avif";

    internal ImageUpload(string documentId, IFormFile file)
    {
        DocumentId = documentId;
        File = file;
    }

    public string DocumentId { get; }

    /// <summary>The file as posted. Its name and type are what the browser claims, so check them before trusting them.</summary>
    public IFormFile File { get; }

    internal string? Source { get; private set; }

    internal string? Error { get; private set; }

    /// <summary>Says where the stored image is: an http or https address, or one relative to the site.</summary>
    public void Accept(string source)
    {
        if (!DocumentUrl.IsImage(source))
        {
            throw new ArgumentException($"'{source}' isn't an http, https or relative address.", nameof(source));
        }

        Source = source;
    }

    public void Reject(string message) => Error = message;
}
