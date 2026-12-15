using System.Text.Json;

namespace KindlingUI.Tests;

public sealed class PresentationTests : KindlingTestContext
{
    private readonly Deck _deck = new Deck()
        .Add(new Slide
        {
            Background = "#102030",
            Notes = "Say <hello>",
            Elements =
            [
                SlideElement.TextBox(new(96, 54, 480, 108, 45), DocumentBlock.Heading(1, "Plan <b>")) with { Style = new() { FontSize = 48, Color = "#ffffff", Align = BlockAlign.Center, Vertical = VerticalAlign.Middle } },
                new() { Kind = ElementKind.Image, Box = new(0, 0, 100, 100), Image = new() { Source = "/a.png", Alt = "A chart" } },
                new() { Kind = ElementKind.Shape, Box = new(0, 0, 100, 50), Style = new() { Shape = SlideShape.Ellipse, Fill = "#ff0000" } },
            ],
        })
        .Add(new Slide());

    private IRenderedComponent<KPresentation> RenderDeck(Action<ComponentParameterCollectionBuilder<KPresentation>>? more = null, bool canSave = true) => Render<KPresentation>(p =>
    {
        p.Add(s => s.Name, $"deck-{Guid.NewGuid():N}").Add(s => s.DocumentId, "doc").Add(s => s.DocumentProvider, _ => Task.FromResult(_deck));
        if (canSave)
        {
            p.Add(s => s.OnSave, (DeckChanges _) => { });
        }

        more?.Invoke(p);
    });

    [Fact]
    public void Every_slide_is_a_labelled_section_before_any_script_runs()
    {
        var pages = RenderDeck().FindAll("[data-k-slot=static] > section");

        Assert.Equal(["Slide 1 of 2", "Slide 2 of 2"], pages.Select(p => p.GetAttribute("aria-label")));
        Assert.Equal("Plan <b>", pages[0].QuerySelector("h1")!.TextContent);
        Assert.Equal("A chart", pages[0].QuerySelector("img")!.GetAttribute("alt"));
        Assert.Equal("Say <hello>", pages[0].QuerySelector("p")!.TextContent);
        Assert.Equal("#ff0000", pages[0].QuerySelector("svg path")!.GetAttribute("fill"));
    }

    [Fact]
    public void A_missing_document_id_fails_when_rendering_rather_than_when_saving()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KPresentation>(p => p.Add(s => s.DocumentProvider, _ => Task.FromResult(_deck))));

        Assert.Contains("DocumentId", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Positions_and_sizes_are_relative_to_the_slide()
    {
        var element = RenderDeck().Find("[data-k-element=e1]");

        Assert.Equal("left:10%;top:10%;width:50%;height:20%;rotate:45deg", element.GetAttribute("style"));
        Assert.Equal("font-size:5cqw;color:#ffffff;text-align:center", element.QuerySelector("[data-k-element-text]")!.GetAttribute("style"));
        Assert.Equal("middle", element.QuerySelector("[data-k-element-text]")!.GetAttribute("data-vertical"));
    }

    [Fact]
    public void A_deck_without_a_save_handler_can_only_be_presented()
    {
        var deck = RenderDeck(canSave: false);

        Assert.Equal(["present"], deck.FindAll("[role=toolbar] button").Select(b => b.GetAttribute("data-k-command")));
        Assert.True(deck.Find("section").HasAttribute("data-k-readonly"));
    }

    [Fact]
    public void What_is_embedded_is_what_the_browser_reads()
    {
        using var embedded = JsonDocument.Parse(RenderDeck().Find("[data-k-slot=data]").TextContent);

        var element = embedded.RootElement.GetProperty("slides")[0].GetProperty("elements")[2];
        Assert.Equal(("shape", "ellipse"), (element.GetProperty("kind").GetString(), element.GetProperty("style").GetProperty("shape").GetString()));
        Assert.False(element.TryGetProperty("isValid", out _));
    }

    [Fact]
    public void Instance_classes_are_added_to_the_theme()
    {
        var deck = RenderDeck(p => p.Add(s => s.Classes, new DeckClasses { Slide = "mine" }));

        Assert.Equal("k-deck__slide mine", deck.Find("[data-k-slide]").ClassName);
        Assert.Contains("k-deck__slide mine", deck.Find("section").GetAttribute("data-k-classes"), StringComparison.Ordinal);
    }

    [Fact]
    public void Content_that_is_not_valid_cannot_be_added()
    {
        var box = new ElementBox(0, 0, 10, 10);

        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Id = "s1" }));
        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Background = "red;}" }));
        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Elements = [SlideElement.TextBox(new(double.NaN, 0, 10, 10))] }));
        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Elements = [new() { Box = box, Style = new() { Color = "url(//x)" } }] }));
        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Elements = [new() { Kind = ElementKind.Image, Box = box, Image = new() { Source = "javascript:1" } }] }));
        Assert.Throws<ArgumentException>(() => _deck.Add(new Slide { Elements = [new() { Kind = ElementKind.Image, Box = box }] }));
    }
}
