using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class DocumentEditorDemo
{
    [Inject] private DocumentStore Documents { get; set; } = default!;
    [Inject] private ImageStore Images { get; set; } = default!;

    private Task<TextDocument> OpenAsync(CancellationToken cancellationToken) =>
        Task.FromResult(TextDocument.Load(Documents.Read("proposal", SampleDocuments.Proposal)));

    private void Save(TextDocumentChanges changes) => Documents.Update("proposal", SampleDocuments.Proposal, stored =>
    {
        var document = TextDocument.Load(stored);
        return changes.ApplyTo(document) ? document.ToArray() : null;
    });
}
