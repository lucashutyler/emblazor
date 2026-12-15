using KindlingUI.Actions;
using KindlingUI.Documents;
using KindlingUI.Theming;

namespace KindlingUI;

/// <summary>
/// A document editor that saves as it's written in. The page shows the document as ordinary HTML; with JavaScript it
/// becomes editable, with headings, lists, links, images and tables, and several people can work in it at once.
/// </summary>
public partial class KDocumentEditor : WholeDocumentToolBase<TextDocument>
{
    /// <summary>Stores a change set. Without it the document is read-only.</summary>
    [Parameter] public EventCallback<TextDocumentChanges> OnSave { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public DocumentClasses? Classes { get; set; }

    private string FormName => FormNameFor("kdocumenteditor", Name);

    private protected override bool CanSave => OnSave.HasDelegate;

    private protected override DocumentHistory HistoryOf(TextDocument document) => document.History;

    private protected override object ContentOf(TextDocument document) => new { document.Revision, document.Blocks };

    private protected override async Task SaveAsync(KindlingAction action, ChangeRequest request)
    {
        var operations = await ChangeRequest.ReadOperationsAsync<DocumentOperation>(action, o => o.IsValid(), Aborted);
        var changes = new TextDocumentChanges(DocumentId, operations, request, Time);
        await OnSave.InvokeAsync(changes);
        AnswerSave(changes.Answer, changes.Rejection, nameof(KDocumentEditor));
    }

    private object ClientClasses() => new
    {
        Handle = Slot(Theme.Document.Handle, Classes?.Handle),
        Text = BlockClasses.For(Theme.Document, Classes),
        Input = Theme.TextField.Input,
        Button = Slot(Theme.Editor.NoticeButton, Classes?.Editor?.NoticeButton),
        Menu = Theme.Menu.Content,
        MenuItem = Theme.Menu.Item,
        MenuDivider = Theme.Menu.Divider,
    };
}

/// <summary>The classes the browser's <c>core/text/render.js</c> draws blocks with.</summary>
internal static class BlockClasses
{
    public static object For(DocumentClasses theme, DocumentClasses? own)
    {
        string? Join(Func<DocumentClasses, string?> slot) => Css.Join(slot(theme), own is null ? null : slot(own));

        return new
        {
            Paragraph = Join(c => c.Paragraph),
            Heading = Join(c => c.Heading),
            List = Join(c => c.List),
            ListItem = Join(c => c.ListItem),
            Quote = Join(c => c.Quote),
            Code = Join(c => c.CodeBlock),
            InlineCode = Join(c => c.InlineCode),
            Link = Join(c => c.Link),
            Image = Join(c => c.Figure),
            Picture = Join(c => c.Image),
            Table = Join(c => c.Table),
            TableCell = Join(c => c.TableCell),
            TableHeaderCell = Join(c => c.TableHeaderCell),
            Divider = Join(c => c.Divider),
        };
    }
}
