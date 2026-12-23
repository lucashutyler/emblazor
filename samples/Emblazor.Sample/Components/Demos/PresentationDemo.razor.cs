using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class PresentationDemo
{
    [Inject] private DocumentStore Documents { get; set; } = default!;
    [Inject] private ImageStore Images { get; set; } = default!;

    private Task<Deck> OpenAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Deck.Load(Documents.Read("kickoff", SampleDecks.Kickoff)));

    private void Save(DeckChanges changes) => Documents.Update("kickoff", SampleDecks.Kickoff, stored =>
    {
        var deck = Deck.Load(stored);
        return changes.ApplyTo(deck) ? deck.ToArray() : null;
    });
}
