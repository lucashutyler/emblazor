using KindlingUI.Documents;

namespace KindlingUI.Tests.Documents;

public class TextDocumentChangesTests
{
    private readonly TestClock _clock = new();
    private TextDocument _document = new TextDocument()
        .Add(DocumentBlock.Heading(1, "Title"))
        .Add(DocumentBlock.Paragraph("One"))
        .Add(DocumentBlock.Paragraph("Two"));

    private SyncAnswer Save(string client, long seq, DocumentOperation[] operations, long? since = null, long? from = null, bool guard = false)
    {
        var request = new ChangeRequest(client, seq, since ?? _document.Revision, from ?? since ?? _document.Revision, guard, client);
        var changes = new TextDocumentChanges("doc", operations, request, _clock);
        if (changes.ApplyTo(_document))
        {
            _document = TextDocument.Load(_document.ToArray());
        }

        return changes.Answer!;
    }

    private static SetBlock Set(string id, string text, int? group = null) => new() { Block = DocumentBlock.Paragraph(text) with { Id = id }, Group = group };

    private static InsertBlock Insert(string id, string? after, string text = "", int at = 0, int? group = null) =>
        new() { After = after, At = at, Block = DocumentBlock.Paragraph(text) with { Id = id }, Group = group };

    private string Text => string.Join('|', _document.Blocks.Select(b => $"{b.Id}:{string.Concat(b.Text?.Select(t => t.Text) ?? [])}"));

    [Fact]
    public void Blocks_are_set_inserted_moved_and_removed_by_id()
    {
        var answer = Save("a", 1, [Set("b2", "1"), Insert("n", "b1", "new"), new MoveBlock { Id = "b3", After = null }, new RemoveBlock { Id = "b1" }]);

        Assert.Equal(1, answer.Revision);
        Assert.Equal("b3:Two|n:new|b2:1", Text);
    }

    [Fact]
    public void A_block_whose_neighbour_is_gone_goes_where_it_was()
    {
        Save("a", 1, [new RemoveBlock { Id = "b2" }]);

        Save("b", 1, [Insert("n", "b2", at: 2)]);

        Assert.Equal("b1:Title|b3:Two|n:", Text);
    }

    [Fact]
    public void A_repeated_change_set_changes_nothing_and_answers_the_same()
    {
        var first = Save("a", 1, [Set("gone", "x"), Set("b2", "mine")]);
        Save("b", 1, [Set("b2", "theirs")]);

        var again = Save("a", 1, [Set("gone", "x"), Set("b2", "mine")], since: 0);

        Assert.Equal("b1:Title|b2:theirs|b3:Two", Text);
        Assert.Equal((first.Saved, 2, DropReasons.Deleted), (again.Saved, again.Revision, Assert.Single(again.Dropped!).Why));
        Assert.Equal(2, Assert.Single(again.Changes!).Revision);
    }

    [Fact]
    public void Joining_two_blocks_is_dropped_whole_when_someone_is_writing_in_one()
    {
        Save("b", 1, [new CheckOutBlock { Id = "b3" }]);

        var answer = Save("a", 1, [Set("b2", "OneTwo", group: 1), new RemoveBlock { Id = "b3", Group = 1 }]);

        Assert.Equal("b1:Title|b2:One|b3:Two", Text);
        Assert.Equal([DropReasons.Group, DropReasons.CheckedOut], answer.Dropped!.Select(d => d.Why));
    }

    [Fact]
    public void A_split_applies_whole_and_takes_the_new_block()
    {
        Save("a", 1, [Set("b2", "O", group: 1), Insert("n", "b2", "ne", group: 1), new CheckOutBlock { Id = "n" }]);

        var other = Save("b", 1, [Set("n", "x"), new CheckOutBlock { Id = "n" }, new MoveBlock { Id = "n", After = null }]);

        Assert.Equal("b1:Title|b2:O|n:ne|b3:Two", Text);
        Assert.All(other.Dropped!, d => Assert.Equal(DropReasons.CheckedOut, d.Why));
        Assert.Equal(3, other.Dropped!.Count);
    }

    [Fact]
    public void A_check_out_runs_out()
    {
        Save("a", 1, [new CheckOutBlock { Id = "b2" }]);
        _clock.Advance(TimeSpan.FromSeconds(46));

        var answer = Save("b", 1, [Set("b2", "free")]);

        Assert.Empty(answer.Dropped!);
        Assert.Empty(answer.Checkouts);
    }

    [Fact]
    public void An_edit_held_back_too_long_leaves_what_others_changed()
    {
        Save("b", 1, [Set("b2", "theirs")]);

        var answer = Save("a", 1, [Set("b2", "old"), Set("b3", "kept")], from: 0, guard: true);

        Assert.Equal("b1:Title|b2:theirs|b3:kept", Text);
        Assert.Equal(DropReasons.Changed, Assert.Single(answer.Dropped!).Why);
    }

    [Fact]
    public void Moving_a_block_does_not_count_as_changing_its_text()
    {
        Save("b", 1, [new MoveBlock { Id = "b2", After = null }]);

        var answer = Save("a", 1, [Set("b2", "mine")], from: 0, guard: true);

        Assert.Empty(answer.Dropped!);
    }

    [Fact]
    public void A_tab_further_behind_than_the_log_is_told_to_reload()
    {
        for (var i = 1; i <= DocumentLimits.MaxLogEntries + 5; i++)
        {
            Save("b", i, [Set("b2", $"{i}")]);
        }

        Assert.True(Save("a", 1, [Set("b3", "x")], since: 1).Reload);
        Assert.Null(Save("a", 2, [Set("b3", "y")]).Reload);
    }

    [Fact]
    public void A_large_change_set_is_logged_as_having_touched_the_document()
    {
        Save("b", 1, [.. Enumerable.Range(0, 5).Select(i => Insert($"n{i}", null, new string('x', 20_000)))]);

        var change = Assert.Single(Save("a", 1, [new CheckOutBlock { Id = "b2" }], since: 0).Changes!);

        Assert.Null(change.Ops);
        Assert.NotNull(change.Touched);
    }

    [Fact]
    public void Content_survives_storage()
    {
        var blocks = new[]
        {
            DocumentBlock.ListItem("done", BlockList.Check, 2) with { Id = "c", Checked = true },
            new DocumentBlock { Id = "i", Kind = BlockKind.Image, Align = BlockAlign.Center, Image = new DocumentImage { Source = "/a.png", Alt = "A", Width = 200 } },
            new DocumentBlock { Id = "t", Kind = BlockKind.Table, Table = DocumentTable.Of([["a", "b"], ["", "d"]]) },
            new DocumentBlock { Id = "r", Text = [new TextRun { Text = "x", Bold = true, Link = "https://example.com" }] },
        };
        var document = blocks.Aggregate(new TextDocument(), (d, b) => d.Add(b));

        var again = TextDocument.Load(document.ToArray());

        Assert.Equal(DocumentToJson(document), DocumentToJson(again));
    }

    private static string DocumentToJson(TextDocument document) => System.Text.Json.JsonSerializer.Serialize(document.Blocks, DocumentJson.Options);

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"format":"kindling-workbook","version":1,"blocks":[]}""")]
    [InlineData("""{"format":"kindling-document","version":2,"blocks":[]}""")]
    public void What_is_not_a_document_is_refused(string content) =>
        Assert.Throws<DocumentFormatException>(() => TextDocument.Load(System.Text.Encoding.UTF8.GetBytes(content)));

    [Theory]
    [InlineData("https://example.com/a?b=c:d", true)]
    [InlineData("/local:8", true)]
    [InlineData("mailto:a@example.com", true)]
    [InlineData("JavaScript:alert(1)", false)]
    [InlineData("java\tscript:alert(1)", false)]
    [InlineData(" javascript:alert(1)", false)]
    [InlineData("data:text/html,x", false)]
    [InlineData("", false)]
    public void Links_follow_an_allow_list(string url, bool allowed) => Assert.Equal(allowed, DocumentUrl.IsLink(url));

    [Fact]
    public void A_split_that_would_go_over_the_limit_leaves_the_paragraph_whole()
    {
        for (var i = _document.Blocks.Count; i < TextDocument.MaxBlocks; i++)
        {
            _document.Add(DocumentBlock.Paragraph(""));
        }

        var answer = Save("a", 1, [Set("b2", "On", group: 1), Insert("n", "b2", "e", group: 1)]);

        Assert.Equal([DropReasons.Group, DropReasons.Limit], answer.Dropped!.Select(d => d.Why));
        Assert.Equal("One", _document.Blocks[1].Text![0].Text);

        answer = Save("a", 2, [new RemoveBlock { Id = "b3", Group = 1 }, Insert("n", "b2", "e", group: 1)]);
        Assert.Empty(answer.Dropped!);
        Assert.Equal(TextDocument.MaxBlocks, _document.Blocks.Count);
    }

    [Fact]
    public void Adding_a_block_after_a_change_set_gives_it_an_id_nobody_has()
    {
        Save("a", 1, [Insert("b4", "b3")]);

        _document.Add(DocumentBlock.Paragraph("Last"));

        Assert.Equal(5, _document.Blocks.Select(b => b.Id).Distinct().Count());
    }
}
