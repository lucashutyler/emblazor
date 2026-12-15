namespace KindlingUI.Sample.Data;

/// <summary>What the sample's presentations hold before anyone has edited them.</summary>
public static class SampleDecks
{
    private static readonly ElementBox Title = new(60, 40, 840, 70);

    public static byte[] Kickoff() => new Deck()
        .Add(new Slide
        {
            Background = "#1e3a8a",
            Notes = "Thank everyone for the questions they sent in beforehand.",
            Elements =
            [
                SlideElement.TextBox(new(80, 180, 800, 80), DocumentBlock.Heading(1, "One queue for every question")) with { Style = new() { Color = "#ffffff", FontSize = 26 } },
                SlideElement.TextBox(new(80, 280, 700, 60), DocumentBlock.Paragraph("Help desk kickoff")) with { Style = new() { Color = "#bfdbfe" } },
                new() { Kind = ElementKind.Shape, Box = new(80, 262, 160, 6), Style = new() { Fill = "#60a5fa" } },
            ],
        })
        .Add(new Slide
        {
            Notes = "Most of the waiting is spent finding the right person.",
            Elements =
            [
                SlideElement.TextBox(Title, DocumentBlock.Heading(1, "Why now")),
                SlideElement.TextBox(new(60, 130, 520, 260),
                    DocumentBlock.ListItem("A question waits eleven hours on average"),
                    DocumentBlock.ListItem("Two of three tools come up for renewal"),
                    DocumentBlock.ListItem("The larger contract renews in May", indent: 1)),
                new()
                {
                    Kind = ElementKind.Shape,
                    Box = new(640, 150, 240, 240),
                    Style = new() { Shape = SlideShape.Ellipse, Fill = "#dbeafe", Stroke = "#2563eb", StrokeWidth = 4, Color = "#1e3a8a", Align = BlockAlign.Center, Vertical = VerticalAlign.Middle },
                    Text = [DocumentBlock.Heading(1, "11 h"), DocumentBlock.Paragraph("to a first reply")],
                },
            ],
        })
        .Add(new Slide
        {
            Elements =
            [
                SlideElement.TextBox(Title, DocumentBlock.Heading(1, "What changes")),
                SlideElement.TextBox(new(60, 140, 840, 200), new DocumentBlock
                {
                    Kind = BlockKind.Table,
                    Table = DocumentTable.Of([["Channel", "Today", "After"], ["Email", "Shared mailbox", "Queue"], ["Chat", "Whoever sees it", "Queue, with a reply in chat"], ["Phone", "Notes by hand", "Ticket opened from the call"]]),
                }),
            ],
        })
        .Add(new Slide
        {
            Elements =
            [
                SlideElement.TextBox(Title, DocumentBlock.Heading(1, "Steps")),
                Step(60, "Agree on categories", "#2563eb"),
                Arrow(310),
                Step(370, "Move email over", "#7c3aed"),
                Arrow(620),
                Step(680, "Move chat and phone", "#db2777"),
            ],
        })
        .ToArray();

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

    private static SlideElement Step(double x, string text, string fill) => new()
    {
        Kind = ElementKind.Shape,
        Box = new(x, 200, 220, 130),
        Style = new() { Shape = SlideShape.Rounded, Fill = fill, Color = "#ffffff", Align = BlockAlign.Center, Vertical = VerticalAlign.Middle },
        Text = [DocumentBlock.Paragraph(text)],
    };

    private static SlideElement Arrow(double x) => new() { Kind = ElementKind.Shape, Box = new(x, 253, 50, 24), Style = new() { Shape = SlideShape.Arrow, Stroke = "#71717a", StrokeWidth = 4 } };
}
