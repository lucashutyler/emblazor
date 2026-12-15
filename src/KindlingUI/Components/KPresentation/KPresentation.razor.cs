using System.Globalization;
using KindlingUI.Actions;
using KindlingUI.Documents;

namespace KindlingUI;

/// <summary>
/// A presentation editor that saves as it's edited and shows the slides full screen. The page has every slide as a
/// section, readable and printable; with JavaScript they become editable, by several people at once.
/// </summary>
public partial class KPresentation : WholeDocumentToolBase<Deck>
{
    /// <summary>Stores a change set. Without it the presentation is read-only, and can still be shown.</summary>
    [Parameter] public EventCallback<DeckChanges> OnSave { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public DeckClasses? Classes { get; set; }

    private string FormName => FormNameFor("kpresentation", Name);

    private protected override bool CanSave => OnSave.HasDelegate;

    private protected override DocumentHistory HistoryOf(Deck document) => document.History;

    private protected override object ContentOf(Deck document) => new { document.Revision, document.Slides };

    private protected override async Task SaveAsync(KindlingAction action, ChangeRequest request)
    {
        var operations = await ChangeRequest.ReadOperationsAsync<DeckOperation>(action, o => o.IsValid(), Aborted);
        var changes = new DeckChanges(DocumentId, operations, request, Time);
        await OnSave.InvokeAsync(changes);
        AnswerSave(changes.Answer, changes.Rejection, nameof(KPresentation));
    }

    private object ClientClasses() => new
    {
        Slide = Slot(Theme.Deck.Slide, Classes?.Slide),
        PrintedNotes = Slot(Theme.Deck.PrintedNotes, Classes?.PrintedNotes),
        SlideItem = Slot(Theme.Deck.SlideItem, Classes?.SlideItem),
        Input = Theme.TextField.Input,
        Button = Slot(Theme.Editor.NoticeButton, Classes?.Editor?.NoticeButton),
        Menu = Theme.Menu.Content,
        MenuItem = Theme.Menu.Item,
        MenuDivider = Theme.Menu.Divider,
    };

    private static string PlaceOf(ElementBox box) => string.Create(CultureInfo.InvariantCulture,
        $"left:{box.X / Deck.Width:0.####%};top:{box.Y / Deck.Height:0.####%};width:{box.Width / Deck.Width:0.####%};height:{box.Height / Deck.Height:0.####%};rotate:{box.Rotation:0.##}deg");

    private static string? LookOf(ElementStyle? style)
    {
        if (style is null)
        {
            return null;
        }

        var size = style.FontSize is { } units ? string.Create(CultureInfo.InvariantCulture, $"font-size:{units / Deck.Width * 100:0.####}cqw;") : "";
        return $"{size}{(style.Color is null ? "" : $"color:{style.Color};")}{(style.Align is null ? "" : $"text-align:{style.Align.Value.ToString().ToLowerInvariant()}")}";
    }

    private static readonly DocumentClasses NoClasses = new();
}
