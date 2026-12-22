namespace Emblazor.TestHost;

/// <summary>What the probe pages' documents, sheets and presentations start with.</summary>
public static class TestDocuments
{
    private static readonly ElementBox Title = new(60, 40, 840, 70);

    public static byte[] SmallDocument() => new TextDocument()
        .Add(DocumentBlock.Heading(1, "Title"))
        .Add(DocumentBlock.Paragraph("First paragraph."))
        .Add(DocumentBlock.Paragraph("Second paragraph."))
        .Add(DocumentBlock.ListItem("Item one"))
        .Add(DocumentBlock.ListItem("Item two"))
        .ToArray();

    /// <summary>Longer than what is embedded in the page, for tests and measurements.</summary>
    public static byte[] LongDocument(int blocks)
    {
        var document = new TextDocument();
        for (var i = 0; i < blocks; i++)
        {
            document.Add(i % 20 == 0
                ? DocumentBlock.Heading(2, $"Section {(i / 20) + 1}") with { Id = $"b{i + 1}" }
                : DocumentBlock.Paragraph($"Paragraph {i + 1}. The quick brown fox jumps over the lazy dog, and the rest of the sentence is here to make the line wrap the way a real one does.") with { Id = $"b{i + 1}" });
        }

        return document.ToArray();
    }

    public static byte[] SmallSheet()
    {
        var workbook = new Workbook();
        workbook.AddSheet("First", Enumerable.Range(1, 20).Select(i => new object?[] { $"Item {i}", i, $"=B{i}*2" }), columns: 8);
        workbook.AddSheet("Second", [["Only row"]], columns: 8);
        return workbook.ToArray();
    }

    /// <summary>A sum in every row, and one over all of them, for tests and measurements.</summary>
    public static byte[] LongSheet(int rows)
    {
        var workbook = new Workbook();
        workbook.AddSheet("Long", Enumerable.Range(1, rows).Select(i => i == 1
            ? new object?[] { "Item 1", 1, 2, 3, "=SUM(B1:D1)", $"=SUM(E1:E{rows})" }
            : [$"Item {i}", i, 2, 3, $"=SUM(B{i}:D{i})"]), columns: 8);
        return workbook.ToArray();
    }

    /// <summary>A title and a body, a shape on a second slide, and a third with nothing on it.</summary>
    public static byte[] SmallDeck() => new Deck()
        .Add(new Slide
        {
            Id = "s1",
            Elements =
            [
                SlideElement.TextBox(new(100, 60, 600, 80), DocumentBlock.Heading(1, "Title")) with { Id = "title" },
                SlideElement.TextBox(new(100, 200, 400, 100), DocumentBlock.Paragraph("Body text")) with { Id = "body" },
            ],
        })
        .Add(new Slide
        {
            Id = "s2",
            Elements = [new() { Id = "box", Kind = ElementKind.Shape, Box = new(300, 200, 200, 100), Style = new() { Fill = "#2563eb" } }],
        })
        .Add(new Slide { Id = "s3" })
        .ToArray();

    /// <summary>More slides than are worth drawing at once, for tests and measurements.</summary>
    public static byte[] LongDeck(int slides)
    {
        var deck = new Deck();
        for (var i = 1; i <= slides; i++)
        {
            deck.Add(new Slide
            {
                Elements =
                [
                    SlideElement.TextBox(Title, DocumentBlock.Heading(1, $"Slide number {i}")),
                    .. Enumerable.Range(0, 12).Select(n => new SlideElement
                    {
                        Kind = ElementKind.Shape,
                        Box = new(60 + (n % 4 * 215), 140 + (n / 4 * 120), 195, 100),
                        Style = new() { Shape = SlideShape.Rounded, Fill = "#dbeafe", Color = "#1e3a8a", FontSize = 16 },
                        Text = [DocumentBlock.Paragraph($"Point {n + 1} of slide {i}, with enough text to wrap onto a second line.")],
                    }),
                ],
            });
        }

        return deck.ToArray();
    }
}
