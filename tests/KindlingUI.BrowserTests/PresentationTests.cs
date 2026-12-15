using static Microsoft.Playwright.Assertions;

namespace KindlingUI.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class PresentationTests(SampleServer server)
{
    private static void Near(double expected, double actual) => Assert.InRange(actual, expected - 3, expected + 3);

    [Fact]
    public async Task An_element_is_moved_resized_and_turned_with_the_pointer()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.DragAsync(tab.Element("body"), 100, 60, holding: "Alt");
        var moved = (await tab.SavedElementAsync("s1", "body")).Box;
        Near(200, moved.X);
        Near(260, moved.Y);

        await tab.DragAsync(tab.Handle("se"), 50, 40);
        var resized = (await tab.SavedElementAsync("s1", "body")).Box;
        Near(450, resized.Width);
        Near(140, resized.Height);
        Assert.Equal((moved.X, moved.Y), (resized.X, resized.Y));

        await tab.DragAsync(tab.Handle("rotate"), 300, 92, holding: "Shift");
        Assert.Equal(90, (await tab.SavedElementAsync("s1", "body")).Box.Rotation);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_dragged_element_is_pulled_onto_the_middle_of_the_slide()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.DragAsync(tab.Element("body"), 177, 23);

        Assert.Equal((280, 220), ((await tab.SavedElementAsync("s1", "body")).Box.X, (await tab.SavedElementAsync("s1", "body")).Box.Y));
        Assert.Equal(0, await tab.Stage.Locator("[data-k-deck-guide]").CountAsync());
    }

    [Fact]
    public async Task Escape_gives_up_a_drag()
    {
        var tab = await PresentationPage.OpenAsync(server);
        var before = (await tab.Element("body").BoundingBoxAsync())!;

        await tab.Page.Mouse.MoveAsync(before.X + 20, before.Y + 20);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(before.X + 120, before.Y + 90, new() { Steps = 3 });
        await tab.Page.Keyboard.PressAsync("Escape");
        await tab.Page.Mouse.UpAsync();

        Assert.Equal(before.X, (await tab.Element("body").BoundingBoxAsync())!.X, 1d);
        Assert.Equal(100, (await tab.SavedElementAsync("s1", "body")).Box.X);
    }

    [Fact]
    public async Task The_keyboard_reaches_moves_writes_and_deletes()
    {
        var tab = await PresentationPage.OpenAsync(server);
        var keyboard = tab.Page.Keyboard;

        await tab.Element("title").FocusAsync();
        await keyboard.PressAsync("Tab");
        await Expect(tab.Element("body")).ToBeFocusedAsync();
        await Expect(tab.Element("body")).ToHaveAttributeAsync("aria-label", "Text box: Body text");
        await keyboard.PressAsync("ArrowRight");
        await keyboard.PressAsync("ControlOrMeta+ArrowDown");
        await keyboard.PressAsync("Shift+ArrowDown");
        await keyboard.PressAsync("Enter");
        await keyboard.TypeAsync(", and more");
        await keyboard.PressAsync("Escape");
        await Expect(tab.Element("body")).ToBeFocusedAsync();

        var body = await tab.SavedElementAsync("s1", "body");
        Assert.Equal((110, 201, 110, "Body text, and more"), (body.Box.X, body.Box.Y, body.Box.Height, PresentationPage.TextOf(body)));

        await keyboard.PressAsync("Delete");
        await Expect(tab.Elements).ToHaveCountAsync(1);
        await keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Element("body")).ToHaveTextAsync("Body text, and more");
        await keyboard.PressAsync("ControlOrMeta+z");
        await Expect(tab.Element("body")).ToHaveTextAsync("Body text");
        Assert.Equal("Body text", PresentationPage.TextOf(await tab.SavedElementAsync("s1", "body")));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Text_is_written_in_place_and_its_box_grows_with_it()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.Element("body").DblClickAsync();
        await tab.Page.Keyboard.PressAsync("End");
        for (var i = 0; i < 4; i++)
        {
            await tab.Page.Keyboard.PressAsync("Enter");
            await tab.Page.Keyboard.TypeAsync("- line");
        }

        await tab.Page.ClickAsync("[data-k-command=bold]");
        await tab.Page.Keyboard.TypeAsync("!");
        await tab.Canvas.ClickAsync(new() { Position = new() { X = 5, Y = 5 } });

        var body = await tab.SavedElementAsync("s1", "body");
        Assert.Equal(5, body.Text!.Count);
        Assert.Equal(BlockKind.ListItem, body.Text[1].Kind);
        Assert.True(body.Text[4].Text![^1].Bold);
        Assert.True(body.Box.Height > 140, $"{body.Box.Height}");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task The_toolbar_formats_what_is_selected()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.Element("body").ClickAsync();
        await tab.Page.ClickAsync("[data-k-command=bold]");
        await tab.Page.ClickAsync("[data-k-command=center]");
        await tab.Page.SelectOptionAsync("[data-k-command=size]", "40");
        await tab.Page.Locator("[data-k-command=color]").EvaluateAsync("e => { e.value = '#ff0000'; e.dispatchEvent(new Event('change', { bubbles: true })); }");
        await Expect(tab.Page.Locator("[data-k-command=bold]")).ToHaveAttributeAsync("aria-pressed", "true");
        await tab.RunAsync("arrange", "Text in the middle");

        var body = await tab.SavedElementAsync("s1", "body");
        Assert.True(body.Text![0].Text![0].Bold);
        Assert.Equal(new ElementStyle { Align = BlockAlign.Center, FontSize = 40, Color = "#ff0000", Vertical = VerticalAlign.Middle }, body.Style);

        await tab.Page.Locator("[data-k-command=background]").EvaluateAsync("e => { e.value = '#102030'; e.dispatchEvent(new Event('change', { bubbles: true })); }");
        Assert.Equal("#102030", (await tab.SavedAsync())[0].Background);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Elements_are_added_and_put_in_front_and_behind()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.RunAsync("insert", "Ellipse");
        await tab.RunAsync("arrange", "Send to back");
        var elements = (await tab.SavedAsync())[0].Elements;
        Assert.Equal(SlideShape.Ellipse, elements[0].Style!.Shape);

        await tab.RunAsync("arrange", "Bring forward");
        elements = (await tab.SavedAsync())[0].Elements;
        Assert.Equal((3, "title", ElementKind.Shape, "body"), (elements.Count, elements[0].Id, elements[1].Kind, elements[2].Id));

        await tab.RunAsync("insert", "Table");
        await tab.Page.Keyboard.TypeAsync("x");
        await tab.RunAsync("table", "Insert row below");
        var table = (await tab.SavedAsync())[0].Elements[^1].Text!.Single().Table!;
        Assert.Equal(4, table.Rows.Count);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Slides_are_added_reordered_and_removed()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.RunAsync("slide", "New slide");
        await Expect(tab.Slides).ToHaveCountAsync(4);
        await Expect(tab.Slides.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(tab.Elements.First.Locator("[data-placeholder]")).ToHaveAttributeAsync("data-placeholder", "Title");
        await tab.Elements.First.DblClickAsync();
        await tab.Page.Keyboard.TypeAsync("Second");
        await Expect(tab.Slides.Nth(1)).ToHaveAttributeAsync("aria-label", "Slide 2 of 4: Second");

        var (last, first) = ((await tab.Slides.Nth(3).BoundingBoxAsync())!, (await tab.Slides.Nth(0).BoundingBoxAsync())!);
        await tab.Page.Mouse.MoveAsync(last.X + 20, last.Y + 20);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(last.X + 20, first.Y + 5, new() { Steps = 6 });
        await tab.Page.Mouse.UpAsync();
        Assert.Equal("s3", (await tab.SavedAsync())[0].Id);

        await tab.Slides.Nth(0).ClickAsync();
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+ArrowDown");
        await tab.Page.Keyboard.PressAsync("ArrowUp");
        await tab.Page.Keyboard.PressAsync("Delete");
        var slides = await tab.SavedAsync();
        Assert.Equal((3, "s3", "s2"), (slides.Count, slides[0].Id, slides[2].Id));
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+z");
        Assert.Equal("s1", (await tab.SavedAsync())[0].Id);
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Only_the_slides_in_view_are_drawn()
    {
        var tab = await PresentationPage.OpenAsync(server, slides: 200);

        await Expect(tab.Slides).ToHaveCountAsync(200);
        await Expect(tab.Slides.First.Locator("[data-k-slide]")).ToBeVisibleAsync();
        Assert.InRange(await tab.Slides.Locator("[data-k-slide]").CountAsync(), 4, 30);

        await tab.Slides.First.ClickAsync();
        await tab.Page.Keyboard.PressAsync("End");
        await Expect(tab.Elements.First).ToHaveTextAsync("Slide number 200");
        await Expect(tab.Slides.Last.Locator("[data-k-slide]")).ToBeVisibleAsync();
        Assert.InRange(await tab.Slides.Locator("[data-k-slide]").CountAsync(), 4, 30);
    }

    [Fact]
    public async Task Presenting_goes_through_the_slides_from_the_keyboard()
    {
        var tab = await PresentationPage.OpenAsync(server);
        await tab.Slides.Nth(1).ClickAsync();

        await tab.Page.ClickAsync("[data-k-command=present]");
        var show = tab.Page.Locator("[data-k-deck-show]");
        await Expect(show.Locator("[aria-live]")).ToHaveTextAsync("Slide 2 of 3");
        Assert.True(await tab.Page.EvaluateAsync<bool>("document.querySelector('[data-k-deck-show]').contains(document.activeElement)"));
        await tab.Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(show.Locator("h1")).ToHaveTextAsync("Title");
        await tab.Page.Keyboard.PressAsync("End");
        await tab.Page.Keyboard.PressAsync("ArrowRight");
        await Expect(show.Locator("[aria-live]")).ToHaveTextAsync("Slide 3 of 3");

        // The browser keeps Escape for leaving the full screen, which a test can only ask for itself.
        await tab.Page.EvaluateAsync("document.fullscreenElement ? document.exitFullscreen() : document.querySelector('[data-k-deck-show]').close()");
        await Expect(show).ToHaveCountAsync(0);
        await Expect(tab.Slides.Nth(2)).ToHaveAttributeAsync("aria-selected", "true");
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Elements_and_slides_are_copied_and_pasted()
    {
        var tab = await PresentationPage.OpenAsync(server);

        await tab.Element("body").ClickAsync();
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        var elements = (await tab.SavedAsync())[0].Elements;
        Assert.Equal((3, 116, "Body text"), (elements.Count, elements[2].Box.X, PresentationPage.TextOf(elements[2])));

        await tab.Slides.Nth(1).ClickAsync();
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        elements = (await tab.SavedAsync())[1].Elements;
        Assert.Equal((2, 100, "Body text"), (elements.Count, elements[1].Box.X, PresentationPage.TextOf(elements[1])));

        await tab.Slides.Nth(0).ClickAsync();
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+c");
        await tab.Slides.Nth(2).ClickAsync();
        await tab.Page.Keyboard.PressAsync("ControlOrMeta+v");
        var slides = await tab.SavedAsync();
        Assert.Equal((4, 3), (slides.Count, slides[3].Elements.Count));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task What_is_pasted_from_elsewhere_becomes_text_tables_and_nothing_else()
    {
        var tab = await PresentationPage.OpenAsync(server);
        await tab.Slides.Nth(2).ClickAsync();

        await tab.PasteAsync("a\tb\n1\t2", "<table data-kindling-sheet=\"x\"><tr><td>a</td><td>b</td></tr><tr><td>1</td><td>2</td></tr></table>");
        await tab.PasteAsync("x", """<h2 onclick="window.hit=1">Head</h2><p>Some <b>bold</b></p><script>window.hit=1</script>""");
        await tab.PasteAsync("x", """<div data-kindling-deck='{"elements":[{"kind":"text","box":{"x":1,"y":2,"width":300,"height":40},"style":{"color":"red;position:fixed"},"text":[{"kind":"paragraph","text":[{"text":"Own","link":"javascript:window.hit=1"}]}]},{"kind":"image","box":{"x":1,"y":2,"width":3,"height":4},"image":{"source":"javascript:window.hit=1"}}]}'></div>""");
        await tab.PasteAsync("plain words");

        var elements = (await tab.SavedAsync())[2].Elements;
        Assert.Equal(4, elements.Count);
        Assert.Equal(["a", "b"], elements[0].Text!.Single().Table!.Rows[0].Select(DocumentPage.TextOf));
        Assert.Equal("Head|Some bold", PresentationPage.TextOf(elements[1]));
        Assert.Equal((null, null), (elements[2].Style, elements[2].Text![0].Text![0].Link));
        Assert.Equal("plain words", PresentationPage.TextOf(elements[3]));
        Assert.False(await tab.Page.EvaluateAsync<bool>("'hit' in window"));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_image_pasted_into_text_is_left_out_and_saving_goes_on()
    {
        var tab = await PresentationPage.OpenAsync(server);
        await tab.Element("body").DblClickAsync();
        await tab.Page.Keyboard.PressAsync("End");

        await tab.PasteAsync("x", """<p>, words</p><img src="/favicon.ico"><p>after</p>""");

        Assert.Equal("Body text, words|after", PresentationPage.TextOf(await tab.SavedElementAsync("s1", "body")));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task An_image_is_uploaded_and_sized_to_fit()
    {
        var tab = await PresentationPage.OpenAsync(server);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => tab.RunAsync("insert", "Image…"));
        await chooser.SetFilesAsync(new FilePayload { Name = "dot.png", MimeType = "image/png", Buffer = png });

        await Expect(tab.Stage.Locator("img[alt=dot]")).ToHaveJSPropertyAsync("naturalWidth", 1);
        var image = (await tab.SavedAsync())[0].Elements[^1];
        Assert.StartsWith("/images/", image.Image!.Source, StringComparison.Ordinal);
        Assert.Equal((1, 1), (image.Box.Width, image.Box.Height));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Elements_are_dragged_onto_another_slide()
    {
        var tab = await PresentationPage.OpenAsync(server);
        var (from, to) = ((await tab.Element("body").BoundingBoxAsync())!, (await tab.Slides.Nth(2).BoundingBoxAsync())!);

        await tab.Page.Mouse.MoveAsync(from.X + 20, from.Y + 20);
        await tab.Page.Mouse.DownAsync();
        await tab.Page.Mouse.MoveAsync(to.X + 40, to.Y + 20, new() { Steps = 8 });
        await tab.Page.Mouse.UpAsync();

        var slides = await tab.SavedAsync();
        Assert.Equal(("title", "Body text"), (slides[0].Elements.Single().Id, PresentationPage.TextOf(slides[2].Elements.Single())));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task Two_people_change_one_presentation()
    {
        var first = await PresentationPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");

        await first.Element("body").DblClickAsync();
        await first.Page.Keyboard.PressAsync("End");
        await first.Page.Keyboard.TypeAsync(" from Ada");
        await Expect(second.Element("body")).ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });

        await second.DragAsync(second.Element("body"), 100, 60);
        await Expect(second.Notice).ToContainTextAsync("Ada is editing this.");
        await second.DragAsync(second.Element("title"), 60, 40, holding: "Alt");

        await Expect(second.Element("body")).ToHaveTextAsync("Body text from Ada", new() { Timeout = 15000 });
        await first.Page.Keyboard.PressAsync("Escape");
        await first.Page.Keyboard.PressAsync("Escape");
        await Expect(second.Element("body")).Not.ToHaveAttributeAsync("data-taken", "Ada", new() { Timeout = 15000 });
        Near(160, (await first.SavedElementAsync("s1", "title")).Box.X);
        Assert.Equal((200, "Body text from Ada"), ((await second.SavedElementAsync("s1", "body")).Box.Y, PresentationPage.TextOf(await second.SavedElementAsync("s1", "body"))));
        await first.NoErrorsAsync();
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task A_slide_removed_by_someone_else_gives_way_to_its_neighbour()
    {
        var first = await PresentationPage.OpenAsync(server, editor: "Ada");
        var second = await first.OpenAnotherAsync("Grace");
        await second.Slides.Nth(1).ClickAsync();

        await first.Slides.Nth(1).ClickAsync();
        await first.RunAsync("slide", "Delete slide");

        await Expect(second.Slides).ToHaveCountAsync(2, new() { Timeout = 15000 });
        await Expect(second.Slides.Nth(1)).ToHaveAttributeAsync("aria-selected", "true");
        await second.NoErrorsAsync();
    }

    [Fact]
    public async Task Notes_are_saved_and_a_refusal_offers_a_copy()
    {
        var tab = await PresentationPage.OpenAsync(server);
        var notes = tab.Root.GetByRole(AriaRole.Textbox, new() { Name = "Speaker notes" });

        await notes.PressSequentiallyAsync("Breathe");
        Assert.Equal("Breathe", (await tab.SavedAsync())[0].Notes);

        await notes.FillAsync("reject me");
        await Expect(tab.Notice).ToContainTextAsync("That word isn't allowed.");
        await Expect(notes).Not.ToBeEditableAsync();
        var download = await tab.Page.RunAndWaitForDownloadAsync(() => tab.Notice.GetByRole(AriaRole.Button, new() { Name = "Download a copy" }).ClickAsync());
        Assert.Contains("reject me", await File.ReadAllTextAsync(await download.PathAsync(), TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_exported_copy_opens_again()
    {
        var tab = await PresentationPage.OpenAsync(server);

        var download = await tab.Page.RunAndWaitForDownloadAsync(() => tab.RunAsync("slide", "Export a copy"));
        var chooser = await tab.Page.RunAndWaitForFileChooserAsync(() => tab.RunAsync("slide", "Open a file…"));
        await chooser.SetFilesAsync(await download.PathAsync());

        await Expect(tab.Slides).ToHaveCountAsync(6);
        var slides = await tab.SavedAsync();
        Assert.Equal("Title|Body text", string.Join('|', slides[1].Elements.Select(PresentationPage.TextOf)));
        await tab.NoErrorsAsync();
    }

    [Fact]
    public async Task A_deck_too_large_for_the_page_is_loaded_after_it()
    {
        var tab = await PresentationPage.OpenAsync(server, slides: 400);

        Assert.Equal("", await tab.Root.Locator("[data-k-slot=data]").TextContentAsync());
        await Expect(tab.Slides).ToHaveCountAsync(400);
        await Expect(tab.Elements.First).ToHaveTextAsync("Slide number 1");
    }

    [Fact]
    public async Task Printing_shows_every_slide_as_it_is_now()
    {
        var tab = await PresentationPage.OpenAsync(server);
        await tab.Element("body").FocusAsync();
        await tab.Page.Keyboard.PressAsync("Delete");
        await tab.Root.GetByRole(AriaRole.Textbox, new() { Name = "Speaker notes" }).FillAsync("Breathe");
        await tab.Page.EvaluateAsync("dispatchEvent(new Event('beforeprint'))");

        await tab.Page.EmulateMediaAsync(new() { Media = Media.Print });

        await Expect(tab.Root.Locator("[data-k-slide-page]")).ToHaveCountAsync(3);
        await Expect(tab.Root.Locator("[data-k-slide-page] [data-k-slide]").First).ToHaveTextAsync("Title");
        await Expect(tab.Root.Locator("[data-k-slide-page]").First.GetByText("Breathe")).ToBeVisibleAsync();
        await Expect(tab.Root.Locator("[data-k-slide-page]").First).ToBeVisibleAsync();
        await Expect(tab.Root.Locator("[data-k-slot=app]")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_slide_show_goes_on_from_the_same_place_when_its_slide_is_removed()
    {
        var first = await PresentationPage.OpenAsync(server);
        var second = await first.OpenAnotherAsync("Grace");
        await first.Slides.Nth(1).ClickAsync();
        await first.Page.ClickAsync("[data-k-command=present]");
        var show = first.Page.Locator("[data-k-deck-show]");
        await Expect(show.Locator("[aria-live]")).ToHaveTextAsync("Slide 2 of 3");

        await second.Slides.Nth(1).ClickAsync();
        await second.Page.Keyboard.PressAsync("Delete");

        await Expect(show.Locator("[aria-live]")).ToHaveTextAsync("Slide 2 of 2", new() { Timeout = 15000 });
    }
}
