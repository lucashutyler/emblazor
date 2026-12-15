using System.Text.Json;

namespace KindlingUI.Tests;

public sealed class DocumentEditorTests : KindlingTestContext
{
    private readonly TextDocument _document = new TextDocument()
        .Add(DocumentBlock.Heading(2, "Plan <b>"))
        .Add(new DocumentBlock { Align = BlockAlign.Center, Text = [new TextRun { Text = "See " }, new TextRun { Text = "this", Bold = true, Link = "https://example.com/" }] })
        .Add(DocumentBlock.ListItem("One", BlockList.Numbered))
        .Add(DocumentBlock.ListItem("Inside", BlockList.Bullet, indent: 1))
        .Add(DocumentBlock.ListItem("Two", BlockList.Numbered))
        .Add(DocumentBlock.ListItem("Ticked", BlockList.Check) with { Checked = true })
        .Add(new DocumentBlock { Kind = BlockKind.Table, Table = DocumentTable.Of([["Name", "Size"], ["a", "1"]]) })
        .Add(new DocumentBlock { Kind = BlockKind.Image, Image = new DocumentImage { Source = "/a.png", Alt = "A chart" } })
        .Add(new DocumentBlock { Kind = BlockKind.Code, Text = [new TextRun { Text = "let a;" }] });

    private IRenderedComponent<KDocumentEditor> RenderEditor(Action<ComponentParameterCollectionBuilder<KDocumentEditor>>? more = null, bool canSave = true) => Render<KDocumentEditor>(p =>
    {
        p.Add(s => s.Name, $"editor-{Guid.NewGuid():N}").Add(s => s.DocumentId, "doc").Add(s => s.DocumentProvider, _ => Task.FromResult(_document));
        if (canSave)
        {
            p.Add(s => s.OnSave, (TextDocumentChanges _) => { });
        }

        more?.Invoke(p);
    });

    [Fact]
    public void The_document_is_semantic_html_before_any_script_runs()
    {
        var article = RenderEditor().Find("article[data-k-slot=static]");

        Assert.Equal("Plan <b>", article.QuerySelector("h2")!.TextContent);
        Assert.Equal("center", article.QuerySelector("p")!.GetAttribute("data-align"));
        Assert.Equal("this", article.QuerySelector("p a[href='https://example.com/'] strong")!.TextContent);
        Assert.Equal(["col", "col"], article.QuerySelectorAll("th").Select(th => th.GetAttribute("scope")));
        Assert.Equal("A chart", article.QuerySelector("figure img")!.GetAttribute("alt"));
        Assert.Equal("let a;", article.QuerySelector("pre code")!.TextContent);
    }

    [Fact]
    public void Nested_items_are_lists_inside_items()
    {
        var article = RenderEditor().Find("article");

        var numbered = article.QuerySelector("ol")!;
        Assert.Equal(2, numbered.Children.Length);
        Assert.Equal("Inside", numbered.QuerySelector("li > ul > li")!.TextContent);
        Assert.True(article.QuerySelector("ul[data-list=check] input[type=checkbox]")!.HasAttribute("checked"));
    }

    [Fact]
    public void A_document_without_a_save_handler_is_read_only()
    {
        var editor = RenderEditor(canSave: false);

        Assert.Empty(editor.FindAll("[role=toolbar]"));
        Assert.True(editor.Find("section").HasAttribute("data-k-readonly"));
    }

    [Fact]
    public void Images_are_offered_only_with_a_handler()
    {
        Assert.False(RenderEditor().Find("section").HasAttribute("data-k-images"));
        Assert.True(RenderEditor(p => p.Add(s => s.OnImageUpload, (ImageUpload _) => { })).Find("section").HasAttribute("data-k-images"));
    }

    [Fact]
    public void A_short_document_is_embedded_and_a_long_one_is_not()
    {
        using var embedded = JsonDocument.Parse(RenderEditor().Find("[data-k-slot=data]").TextContent);
        Assert.Equal(_document.Blocks.Count, embedded.RootElement.GetProperty("blocks").GetArrayLength());

        for (var i = 0; i < 20; i++)
        {
            _document.Add(DocumentBlock.Paragraph(new string('x', 20_000)));
        }

        Assert.Equal("", RenderEditor().Find("[data-k-slot=data]").TextContent);
    }

    [Fact]
    public void Instance_classes_are_added_to_the_theme_in_both_renderings()
    {
        var editor = RenderEditor(p => p.Add(s => s.Classes, new DocumentClasses { Paragraph = "mine" }));

        Assert.Equal("k-document__p mine", editor.Find("article p").ClassName);
        Assert.Contains("k-document__p mine", editor.Find("section").GetAttribute("data-k-classes"), StringComparison.Ordinal);
    }

    [Fact]
    public void Unsafe_content_cannot_be_added()
    {
        Assert.Throws<ArgumentException>(() => _document.Add(new DocumentBlock { Text = [new TextRun { Text = "x", Link = "javascript:alert(1)" }] }));
        Assert.Throws<ArgumentException>(() => _document.Add(DocumentBlock.Heading(7, "x")));
        Assert.Throws<ArgumentException>(() => _document.Add(DocumentBlock.Paragraph("x") with { Id = "b1" }));
    }
}
