using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;
using static Microsoft.Playwright.Assertions;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class DocumentEditorTests(SampleServer server)
{
    private const string Title = "Title";
    private const string First = "First paragraph.";
    private const string Second = "Second paragraph.";

    [Fact]
    public async Task Writing_splitting_and_joining_paragraphs_is_saved()
    {
        var tab = await DocumentPage.OpenAsync(server);

        await tab.CaretAsync(First, 5);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.TypeAsync("New");
        await tab.ShowsAsync(Title, "First", "New paragraph.", Second, "Item one", "Item two");
        Assert.Equal(["Heading 1: Title", "Paragraph: First", "Paragraph: New paragraph.", $"Paragraph: {Second}", "ListItem: Item one", "ListItem: Item two"], await tab.SavedBlocksAsync());

        await tab.CaretAsync("New paragraph.", 0);
        await tab.Page.Keyboard.PressAsync("Backspace");
        await tab.Page.Keyboard.TypeAsync(", ");
        await tab.ShowsAsync(Title, "First, New paragraph.", Second, "Item one", "Item two");
        Assert.Equal("Paragraph: First, New paragraph.", (await tab.SavedBlocksAsync())[1]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Undo_takes_back_a_word_typed_at_once_and_redo_brings_it_back()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 5);

        await tab.Page.Keyboard.TypeAsync(" new");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.ShowsAsync(Title, "First new", " paragraph.", Second, "Item one", "Item two");

        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, "First new paragraph.", Second, "Item one", "Item two");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+Shift+z");
        await tab.ShowsAsync(Title, "First new paragraph.", Second, "Item one", "Item two");
        Assert.Equal("Paragraph: First new paragraph.", (await tab.SavedBlocksAsync())[1]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Formatting_applies_to_the_selection_and_to_what_is_typed_next()
    {
        var tab = await DocumentPage.OpenAsync(server);

        await tab.CaretAsync(First, 0, First, 5);
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+b");
        await Expect(tab.Surface.Locator("p strong")).ToHaveTextAsync("First");
        await Expect(tab.Page.Locator("[data-e-command=bold]")).ToHaveAttributeAsync("aria-pressed", "true");

        await tab.CaretAsync(Second, Second.Length);
        await tab.Page.ClickAsync("[data-e-command=italic]");
        await tab.Page.Keyboard.TypeAsync(" Really");
        await Expect(tab.Surface.Locator("p em")).ToHaveTextAsync(" Really");

        await tab.SavedAsync();
        Assert.True(tab.Stored().Blocks[1].Text![0].Bold);
        Assert.Equal((" Really", true), (tab.Stored().Blocks[2].Text![1].Text, tab.Stored().Blocks[2].Text![1].Italic));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Markers_at_the_start_of_a_line_make_headings_and_lists()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(Second, Second.Length);

        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.TypeAsync("## Steps");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.TypeAsync("1. one");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Tab");
        await tab.Page.Keyboard.TypeAsync("inner");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.TypeAsync("two");

        await Expect(tab.Block("two").And(tab.Page.Locator("ol"))).ToHaveAttributeAsync("start", "2");
        Assert.Equal(["Heading 2: Steps", "ListItem: one", "ListItem 1: inner", "ListItem: two"], (await tab.SavedBlocksAsync())[3..7]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Replacing_a_selection_across_blocks_leaves_one()
    {
        var tab = await DocumentPage.OpenAsync(server);

        await tab.CaretAsync(First, 6, "Item one", 5);
        await tab.Page.Keyboard.TypeAsync("and ");

        await tab.ShowsAsync(Title, "First and one", "Item two");
        Assert.Equal("Paragraph: First and one", (await tab.SavedBlocksAsync())[1]);
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Typing_while_a_selection_is_checked_out_is_undone_with_what_follows()
    {
        var tab = await DocumentPage.OpenAsync(server);
        var answer = new TaskCompletionSource();
        await tab.Page.RouteAsync("**/probe/document*", async route =>
        {
            await answer.Task;
            await route.ContinueAsync();
        });

        await tab.CaretAsync(First, 6, "Item one", 5);
        await tab.Page.Keyboard.TypeAsync("an");
        answer.SetResult();
        await tab.ShowsAsync(Title, "First anone", "Item two");
        await tab.Page.Keyboard.TypeAsync("d ");
        await tab.ShowsAsync(Title, "First and one", "Item two");

        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, "First aone", "Item two");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_input_method_writes_through_the_browser_and_is_saved()
    {
        TestBrowser.RequireChromium("Composing with an input method can only be driven through Chromium's DevTools protocol.");
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 5);
        var session = await tab.Page.Context.NewCDPSessionAsync(tab.Page);

        await session.SendAsync("Input.imeSetComposition", new() { ["text"] = "に", ["selectionStart"] = 1, ["selectionEnd"] = 1 });
        await session.SendAsync("Input.imeSetComposition", new() { ["text"] = "にほ", ["selectionStart"] = 2, ["selectionEnd"] = 2 });
        await session.SendAsync("Input.insertText", new() { ["text"] = "日本" });
        await tab.Page.Keyboard.TypeAsync("!");

        await tab.ShowsAsync(Title, "First日本! paragraph.", Second, "Item one", "Item two");
        Assert.Equal("Paragraph: First日本! paragraph.", (await tab.SavedBlocksAsync())[1]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Backspace_removes_a_whole_emoji()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, First.Length);

        await tab.PasteAsync("👩‍👩‍👧é");
        await tab.Page.Keyboard.PressAsync("Backspace");
        await tab.Page.Keyboard.PressAsync("Backspace");

        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
    }

    [Fact]
    public async Task Pasted_html_becomes_blocks_and_nothing_else()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 6);

        await tab.PasteAsync("x", """
            <style>p{color:red}</style><h2 onclick="window.hit=1">Head</h2>
            <p style="color:red">Some <b>bold</b> and <a href="javascript:window.hit=1">bad</a> <a href="https://example.com/">good</a></p>
            <ul><li>a<ul><li>b</li></ul></li></ul><img src=x onerror="window.hit=1"><script>window.hit=1</script><iframe src="/"></iframe>
            <table><tr><th>T</th></tr><tr><td>v</td></tr></table>
            """);

        Assert.Equal(["Paragraph: First ", "Heading 2: Head", "Paragraph: Some bold and bad good", "ListItem: a", "ListItem 1: b", "Table: ", "Paragraph: paragraph."], (await tab.SavedBlocksAsync())[1..8]);
        Assert.Equal("https://example.com/", Assert.Single(tab.Stored().Blocks[3].Text!, r => r.Link is not null).Link);
        Assert.Equal(0, await tab.Surface.Locator("script, iframe, style, [onclick], [onerror]").CountAsync());
        Assert.False(await tab.Page.EvaluateAsync<bool>("'hit' in window"));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Office_and_google_markup_keeps_its_structure()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync("Item two", 8);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Enter");

        await tab.PasteAsync("x", """
            <html><body><!--StartFragment--><p class=MsoNormal>Word <b>text</b><o:p></o:p></p>
            <p class=MsoListParagraph style='margin-left:.5in;mso-list:l0 level1 lfo1'><![if !supportLists]><span style='mso-list:Ignore'>·<span>&nbsp;&nbsp;</span></span><![endif]>First</p>
            <p class=MsoListParagraph style='mso-list:l1 level2 lfo2'><span style='mso-list:Ignore'>1.<span>&nbsp;</span></span>Second</p><!--EndFragment--></body></html>
            """);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.PasteAsync("x", """
            <b style="font-weight:normal;" id="docs-internal-guid-1"><p dir="ltr"><span style="font-weight:700">Docs</span><span style="font-weight:400;text-decoration:underline"> text</span></p>
            <ul><li aria-level="2"><p role="presentation"><span>Deep</span></p></li></ul></b>
            """);

        var saved = await tab.SavedBlocksAsync();
        Assert.Equal(["Paragraph: Word text", "ListItem: First", "ListItem 1: Second", "Paragraph: Docs text", "ListItem 1: Deep"], saved[5..]);
        var docs = tab.Stored().Blocks[8].Text!;
        Assert.Equal((true, null, true), (docs[0].Bold, docs[1].Bold, docs[1].Underline));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_copied_selection_pastes_as_it_was()
    {
        var tab = await DocumentPage.OpenAsync(server);

        await tab.CaretAsync(Title, 0, "Item one", 8);
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.CaretAsync("Item two", 8);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");

        Assert.Equal(["ListItem: Item two", "Heading 1: Title", $"Paragraph: {First}", $"Paragraph: {Second}", "ListItem: Item one"], (await tab.SavedBlocksAsync())[4..]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Markdown_opens_and_exports()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync("Item two", 8);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.Page.Keyboard.PressAsync("Enter");

        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => tab.RunAsync("file", "Open a file…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "notes.md", MimeType = "text/markdown", Buffer = "# Notes\n\n- [x] done\n\n| a | b |\n|---|---|\n| 1 | **2** |\n\nEnd"u8.ToArray() });

        Assert.Equal(["Heading 1: Notes", "ListItem: done", "Table: ", "Paragraph: End"], (await tab.SavedBlocksAsync())[5..]);
        var download = await tab.Page.RunAndWaitForDownloadAsync(() => tab.RunAsync("file", "Export as Markdown"));
        var exported = await File.ReadAllTextAsync(await download.PathAsync(), TestContext.Current.CancellationToken);
        Assert.Equal("Probe.md", download.SuggestedFilename);
        Assert.Contains("- Item two\n\n# Notes\n\n- [x] done\n\n| a | b |\n| --- | --- |\n| 1 | **2** |\n\nEnd\n", exported, StringComparison.Ordinal);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Tables_are_filled_in_with_tab_and_reshaped_from_the_menu()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, First.Length);
        await tab.Page.Keyboard.PressAsync("Enter");
        await tab.RunAsync("insert", "Table");

        await tab.Surface.Locator("th").First.ClickAsync();
        await tab.Page.Keyboard.TypeAsync("a");
        await tab.Page.Keyboard.PressAsync("Tab");
        await tab.Page.Keyboard.TypeAsync("b");
        await tab.RunAsync("table", "Insert column right");
        await tab.RunAsync("table", "Insert row below");
        await tab.Page.Keyboard.TypeAsync("c");
        await tab.RunAsync("table", "Delete rows");

        await tab.SavedAsync();
        var table = Assert.Single(tab.Stored().Blocks, b => b.Kind == BlockKind.Table).Table!;
        Assert.Equal((3, 4), (table.Rows.Count, table.Rows[0].Count));
        Assert.Equal(["a", "b", "", ""], table.Rows[0].Select(DocumentPage.TextOf));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_image_is_uploaded_and_referenced_and_a_false_one_is_refused()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, First.Length);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => tab.RunAsync("insert", "Image…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "chart.png", MimeType = "image/png", Buffer = png });
        await Expect(tab.Surface.Locator("img[alt=chart]")).ToHaveJSPropertyAsync("naturalWidth", 1);

        chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => tab.RunAsync("insert", "Image…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "page.png", MimeType = "image/png", Buffer = "<script>"u8.ToArray() });
        await Expect(tab.Notice).ToContainTextAsync("isn't a PNG");

        await tab.SavedAsync();
        Assert.StartsWith("/images/", Assert.Single(tab.Stored().Blocks, b => b.Kind == BlockKind.Image).Image!.Source, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Links_are_checked_before_they_are_made()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 0, First, 5);
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+k");
        var address = tab.Page.GetByRole(AriaRole.Textbox, new() { Name = "Web address" });

        await address.FillAsync("javascript:alert(1)");
        await address.PressAsync("Enter");
        await Expect(tab.Page.Locator("dialog[open]")).ToContainTextAsync("isn't an address");
        await address.FillAsync("example.com");
        await address.PressAsync("Enter");

        await Expect(tab.Surface.Locator("a[href='https://example.com']")).ToHaveTextAsync("First");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+k");
        await Expect(address).ToHaveValueAsync("https://example.com");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Blocks_move_by_dragging_and_from_the_keyboard()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.Block(Second).HoverAsync();
        var handle = (await tab.Root.Locator("[data-e-document-handle]").BoundingBoxAsync())!;
        var title = (await tab.Block(Title).BoundingBoxAsync())!;

        await tab.Page.Mouse.MoveAsync(handle.X + 5, handle.Y + 5);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(handle.X + 5, title.Y + 2, new() { Steps = 5 });
        await tab.Page.Mouse.UpAsync();
        await tab.ShowsAsync(Second, Title, First, "Item one", "Item two");

        await tab.CaretAsync("Item two", 0);
        await tab.Page.Keyboard.PressAsync("Alt+Shift+ArrowUp");
        await tab.ShowsAsync(Second, Title, First, "Item two", "Item one");
        Assert.Equal("ListItem: Item one", (await tab.SavedBlocksAsync())[4]);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_paragraph_someone_is_writing_in_cannot_be_written_in_or_joined()
    {
        var first = await DocumentPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");

        await first.CaretAsync(Second, 0);
        await first.Page.Keyboard.TypeAsync("My ");
        await Expect(second.Block(Second)).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await Expect(second.Block(Second)).ToHaveAttributeAsync("contenteditable", "false");

        await second.CaretAsync("Item one", 0);
        await second.Page.Keyboard.PressAsync("Backspace");
        await second.CaretAsync("Item one", 0);
        await second.Page.Keyboard.PressAsync("Backspace");
        await Expect(second.Notice).ToContainTextAsync("Ada is editing this.");
        await second.ShowsAsync(Title, First, "My Second paragraph.", "Item one", "Item two");

        await first.CaretAsync(Title, 0);
        await Expect(second.Block(Second)).Not.ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task A_join_changes_nothing_when_the_other_half_was_just_taken()
    {
        var first = await DocumentPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.CaretAsync(First, First.Length);
        await first.Page.Keyboard.TypeAsync(" Mine");
        await first.SavedAsync();

        // The second tab hasn't heard of it yet, so it has to ask.
        await second.CaretAsync(Second, 0);
        await second.Page.Keyboard.PressAsync("Backspace");

        await Expect(second.Notice).ToContainTextAsync("Ada is editing this.", new() { Timeout = 10000 });
        await second.ShowsAsync(Title, "First paragraph. Mine", Second, "Item one", "Item two");
        Assert.Equal(5, second.Stored().Blocks.Count);
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task Two_people_write_in_different_paragraphs_at_once()
    {
        var first = await DocumentPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.CaretAsync(First, First.Length);
        await second.CaretAsync(Second, Second.Length);

        await Task.WhenAll(first.Page.Keyboard.TypeAsync(" From Ada.", new() { Delay = 40 }), second.Page.Keyboard.TypeAsync(" From Grace.", new() { Delay = 40 }));

        string[] both = [Title, "First paragraph. From Ada.", "Second paragraph. From Grace.", "Item one", "Item two"];
        await first.ShowsAsync(both);
        await second.ShowsAsync(both);
        await first.SavedAsync();
        await second.SavedAsync();
        Assert.Equal(both, first.Stored().Blocks.Select(b => DocumentPage.TextOf(b.Text)));
    }

    [Fact]
    public async Task A_refused_save_stops_editing_and_says_why()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 0);

        await tab.Page.Keyboard.TypeAsync("reject me ");

        await Expect(tab.Notice).ToContainTextAsync("That word isn't allowed.", new() { Timeout = 10000 });
        await Expect(tab.Surface).ToHaveAttributeAsync("contenteditable", "false");
        await Expect(tab.Block("reject me")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task A_long_document_is_fetched_whole_and_edits_where_it_is_scrolled_to()
    {
        var tab = await DocumentPage.OpenAsync(server, blocks: 5000);
        await Expect(tab.Surface.Locator(":scope > *")).ToHaveCountAsync(5000);

        await tab.Block("Paragraph 4990.").ClickAsync();
        await tab.Page.Keyboard.TypeAsync("Z");

        await tab.SavedAsync();
        Assert.Contains('Z', DocumentPage.TextOf(tab.Stored().Blocks[4989].Text));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Without_scripts_the_document_is_read_as_a_page()
    {
        await using var context = await server.NewContextAsync(new() { JavaScriptEnabled = false });
        var page = await context.NewPageAsync();
        await page.GotoAsync($"/probe/document?doc={Guid.NewGuid():N}");

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = Title })).ToBeVisibleAsync();
        await Expect(page.Locator("article li")).ToHaveTextAsync(["Item one", "Item two"]);
        await Expect(page.GetByRole(AriaRole.Toolbar)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task An_input_method_keeps_its_place_while_the_paragraph_is_reserved()
    {
        TestBrowser.RequireChromium("Composing with an input method can only be driven through Chromium's DevTools protocol.");
        var tab = await DocumentPage.OpenAsync(server, editor: "Ada");
        var other = await tab.OpenAnotherAsync("Grace");
        await tab.CaretAsync(First, 5);
        var session = await tab.Page.Context.NewCDPSessionAsync(tab.Page);

        await session.SendAsync("Input.imeSetComposition", new() { ["text"] = "に", ["selectionStart"] = 1, ["selectionEnd"] = 1 });
        await Expect(other.Block("First")).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        await tab.SavedAsync();
        Assert.Equal(6, await tab.Page.EvaluateAsync<int>("getSelection().focusOffset"));
        await session.SendAsync("Input.imeSetComposition", new() { ["text"] = "にほ", ["selectionStart"] = 2, ["selectionEnd"] = 2 });
        await session.SendAsync("Input.insertText", new() { ["text"] = "日本" });

        await tab.ShowsAsync(Title, "First日本 paragraph.", Second, "Item one", "Item two");
        Assert.Equal("Paragraph: First日本 paragraph.", (await tab.SavedBlocksAsync())[1]);
    }

    [Fact]
    public async Task Text_cut_out_of_a_line_goes_back_with_its_spaces()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, 5, First, 15);
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+x");
        await tab.ShowsAsync(Title, "First.", Second, "Item one", "Item two");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");

        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
        Assert.Equal($"Paragraph: {First}", (await tab.SavedBlocksAsync())[1]);
    }

    [Fact]
    public async Task Undo_gives_back_a_paragraph_that_backspace_was_held_through()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(Second, 2);
        for (var i = 0; i < 3; i++)
        {
            await tab.Page.Keyboard.PressAsync("Backspace");
        }

        await tab.ShowsAsync(Title, "First paragraph.cond paragraph.", "Item one", "Item two");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        await tab.ShowsAsync(Title, First, Second, "Item one", "Item two");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_paragraph_joined_away_by_the_person_who_has_it_disappears_for_others()
    {
        var first = await DocumentPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await first.CaretAsync(Second, 0);
        await first.Page.Keyboard.TypeAsync("My ");
        await Expect(second.Block(Second)).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });

        await first.CaretAsync("My Second paragraph.", 0);
        await first.Page.Keyboard.PressAsync("Backspace");

        await second.ShowsAsync(Title, "First paragraph.My Second paragraph.", "Item one", "Item two");
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task An_empty_document_can_be_written_in()
    {
        var document = Guid.NewGuid().ToString("N");
        server.Data.Documents.Read($"text/{document}", () => new TextDocument().ToArray());
        var tab = await DocumentPage.OpenAsync(server, document);

        await tab.Surface.FocusAsync();
        await tab.Page.Keyboard.TypeAsync("Hello");

        await tab.ShowsAsync("Hello");
        Assert.Equal(["Paragraph: Hello"], await tab.SavedBlocksAsync());
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Pasted_text_too_long_for_one_paragraph_is_divided_and_saved()
    {
        var tab = await DocumentPage.OpenAsync(server);
        await tab.CaretAsync(First, First.Length);

        await tab.PasteAsync("x", $"<pre>{string.Join('\n', Enumerable.Range(0, 4000).Select(i => $"line {i:0000}"))}</pre>");

        var blocks = await tab.SavedBlocksAsync();
        Assert.Equal(2, blocks.Count(block => block.StartsWith("Code: line", StringComparison.Ordinal)));
        Assert.Contains(blocks, block => block.EndsWith("line 3999", StringComparison.Ordinal));
    }
}
