using KindlingUI.Documents;

namespace KindlingUI.Tests.Documents;

public class DeckChangesTests
{
    private static readonly ElementBox Box = new(10, 10, 100, 50);
    private static readonly ElementBox Elsewhere = new(50, 60, 100, 50, 30);

    private readonly TestClock _clock = new();
    private Deck _deck = new Deck()
        .Add(new Slide { Elements = [SlideElement.TextBox(Box, DocumentBlock.Paragraph("One")), new() { Kind = ElementKind.Shape, Box = Box }] })
        .Add(new Slide { Notes = "n" });

    private SyncAnswer Save(string client, long seq, DeckOperation[] operations, long? since = null, bool guard = false)
    {
        var request = new ChangeRequest(client, seq, since ?? _deck.Revision, since ?? _deck.Revision, guard, client);
        var changes = new DeckChanges("doc", operations, request, _clock);
        if (changes.ApplyTo(_deck))
        {
            _deck = Deck.Load(_deck.ToArray());
        }

        return changes.Answer!;
    }

    private static SetElement Set(string element, ElementBox? box = null, IReadOnlyList<DocumentBlock>? text = null, ElementStyle? style = null, int? group = null) =>
        new() { Slide = "s1", Element = element, Box = box, Text = text, Style = style, Group = group };

    private string Order => string.Join('|', _deck.Slides.Select(s => $"{s.Id}:{string.Join(',', s.Elements.Select(e => e.Id))}"));

    [Fact]
    public void Slides_and_elements_are_added_moved_and_removed_by_id()
    {
        Save("a", 1,
        [
            new InsertSlide { After = "s1", At = 1, Slide = new Slide { Id = "n" } },
            new InsertElement { Slide = "n", Element = new() { Id = "x", Box = Box } },
            new InsertElement { Slide = "n", After = "x", Element = new() { Id = "y", Box = Box } },
            new MoveElement { Slide = "n", Element = "y", After = null },
            new MoveSlide { Slide = "s2", After = null },
            new RemoveElement { Slide = "s1", Element = "e1" },
        ]);

        Assert.Equal("s2:|s1:e2|n:y,x", Order);
        Save("b", 1, [new RemoveSlide { Slide = "n" }]);
        Assert.Equal("s2:|s1:e2", Order);
    }

    [Fact]
    public void People_changing_different_things_about_one_element_both_keep_theirs()
    {
        Save("a", 1, [Set("e1", box: Elsewhere)], since: 0);
        var answer = Save("b", 1, [Set("e1", style: new() { Color = "#ff0000" })], since: 0);

        var element = _deck.Slides[0].Elements[0];
        Assert.Empty(answer.Dropped!);
        Assert.Equal((Elsewhere, "#ff0000", "One"), (element.Box, element.Style!.Color, element.Text![0].Text![0].Text));
    }

    [Fact]
    public void An_element_someone_is_changing_is_theirs()
    {
        Save("a", 1, [new CheckOutElement { Slide = "s1", Element = "e1" }]);

        var answer = Save("b", 1, [Set("e1", box: Elsewhere), new RemoveElement { Slide = "s1", Element = "e1" }, new CheckOutElement { Slide = "s1", Element = "e1" }, Set("e2", box: Elsewhere)]);

        Assert.Equal([DropReasons.CheckedOut, DropReasons.CheckedOut, DropReasons.CheckedOut], answer.Dropped!.Select(d => d.Why));
        Assert.Equal([Box, Elsewhere], _deck.Slides[0].Elements.Select(e => e.Box));
        Assert.Empty(Save("a", 2, [new CheckInElement { Slide = "s1", Element = "e1" }]).Dropped!);
        Assert.Empty(Save("b", 2, [Set("e1", box: Elsewhere)]).Dropped!);
    }

    [Fact]
    public void A_slide_is_not_removed_under_someone_working_on_it()
    {
        Save("a", 1, [new CheckOutElement { Slide = "s1", Element = "e2" }]);

        var answer = Save("b", 1, [new RemoveSlide { Slide = "s1" }]);

        Assert.Equal(DropReasons.CheckedOut, Assert.Single(answer.Dropped!).Why);
        Assert.Equal("s1:e1,e2|s2:", Order);
    }

    [Fact]
    public void After_a_long_absence_what_others_changed_stays()
    {
        Save("a", 1, [Set("e1", box: Elsewhere)]);

        var answer = Save("b", 1, [Set("e1", box: new(1, 1, 5, 5)), new RemoveSlide { Slide = "s1" }, Set("e2", box: Elsewhere)], since: 0, guard: true);

        Assert.Equal([DropReasons.Changed, DropReasons.Changed], answer.Dropped!.Select(d => d.Why));
        Assert.Equal([Elsewhere, Elsewhere], _deck.Slides[0].Elements.Select(e => e.Box));
    }

    [Fact]
    public void A_group_with_something_gone_in_it_changes_nothing()
    {
        Save("a", 1, [new RemoveElement { Slide = "s1", Element = "e2" }]);

        var answer = Save("b", 1, [Set("e1", box: Elsewhere, group: 1), Set("e2", box: Elsewhere, group: 1)], since: 0);

        Assert.Equal([DropReasons.Group, DropReasons.Deleted], answer.Dropped!.Select(d => d.Why));
        Assert.Equal(Box, _deck.Slides[0].Elements[0].Box);
    }

    [Fact]
    public void Text_cannot_be_put_on_an_image()
    {
        Save("a", 1, [new InsertElement { Slide = "s2", Element = new() { Id = "i", Kind = ElementKind.Image, Box = Box, Image = new() { Source = "/a.png" } } }]);

        var answer = Save("a", 2, [new SetElement { Slide = "s2", Element = "i", Text = [DocumentBlock.Paragraph("x") with { Id = "b" }] }]);

        Assert.Equal(DropReasons.Limit, Assert.Single(answer.Dropped!).Why);
        Assert.Null(_deck.Slides[1].Elements[0].Text);
    }

    [Fact]
    public void A_slides_own_properties_are_set_cleared_and_left_alone()
    {
        Save("a", 1, [new SetSlide { Slide = "s2", Background = "#102030" }]);
        Assert.Equal(("#102030", "n"), (_deck.Slides[1].Background, _deck.Slides[1].Notes));

        Save("a", 2, [new SetSlide { Slide = "s2", Background = "", Notes = "" }]);
        Assert.Equal((null, null), (_deck.Slides[1].Background, _deck.Slides[1].Notes));
    }

    [Fact]
    public void A_group_with_one_member_that_does_not_fit_changes_nothing()
    {
        var elements = Enumerable.Range(0, Deck.MaxElements - 2).Select(i => new InsertElement { Slide = "s1", Element = new() { Id = $"n{i}", Box = Box } });
        Save("a", 1, [.. elements]);

        var full = Save("a", 2, [Set("e1", box: Elsewhere, group: 1), new InsertElement { Slide = "s1", Element = new() { Id = "one-more", Box = Box }, Group = 1 }]);
        var wrongKind = Save("a", 3, [Set("e1", box: Elsewhere, group: 1), Set("e2", text: [], group: 1) with { Image = new() { Source = "/a.png" } }]);

        Assert.Equal([DropReasons.Group, DropReasons.Limit], full.Dropped!.Select(d => d.Why));
        Assert.Equal([DropReasons.Group, DropReasons.Limit], wrongKind.Dropped!.Select(d => d.Why));
        Assert.Equal(Box, _deck.Slides[0].Elements[0].Box);
    }

    [Fact]
    public void Slides_added_after_others_were_removed_get_ids_nobody_has()
    {
        Save("a", 1, [new RemoveSlide { Slide = "s1" }]);

        _deck.Add(new Slide()).Add(new Slide { Elements = [new() { Id = "e2", Kind = ElementKind.Shape, Box = Box }, new() { Kind = ElementKind.Shape, Box = Box }] });

        Assert.Equal(["s2", "s3", "s4"], _deck.Slides.Select(s => s.Id).Order());
        Assert.Equal(["e2", "e3"], _deck.Slides[2].Elements.Select(e => e.Id));
    }
}
