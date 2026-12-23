namespace Emblazor.Sample.Data;

/// <summary>What the sample's documents hold before anyone has edited them.</summary>
public static class SampleDocuments
{
    public static byte[] Budget()
    {
        var workbook = new Workbook();
        workbook.AddSheet("Budget",
        [
            ["Department", "Q1", "Q2", "Q3", "Q4", "Year"],
            ["Engineering", 182000, 191500, 204000, 210500, "=SUM(B2:E2)"],
            ["Design", 64000, 66500, 66500, 71000, "=SUM(B3:E3)"],
            ["Marketing", 88000, 120500, 97000, 134000, "=SUM(B4:E4)"],
            ["Support", 51000, 52500, 55000, 58500, "=SUM(B5:E5)"],
            ["Total", "=SUM(B2:B5)", "=SUM(C2:C5)", "=SUM(D2:D5)", "=SUM(E2:E5)", "=SUM(F2:F5)"],
            ["Largest share", "=ROUND(MAX(B2:B5)/B6,3)", "=ROUND(MAX(C2:C5)/C6,3)", "=ROUND(MAX(D2:D5)/D6,3)", "=ROUND(MAX(E2:E5)/E6,3)", "=ROUND(MAX(F2:F5)/F6,3)"],
        ], columns: 12);
        workbook.AddSheet("Assumptions",
        [
            ["Headcount growth", 0.08],
            ["Salary increase", 0.035],
            ["Next year, total", "=Budget!F6*(1+B1)*(1+B2)"],
        ], columns: 12);
        return workbook.ToArray();
    }

    public static byte[] Proposal() => new TextDocument()
        .Add(DocumentBlock.Heading(1, "Moving the help desk to one queue"))
        .Add(new DocumentBlock
        {
            Text =
            [
                new TextRun { Text = "Support answers questions in three places today. This proposes " },
                new TextRun { Text = "one queue for all of them", Bold = true },
                new TextRun { Text = ", and says what has to happen first. The " },
                new TextRun { Text = "budget", Link = "/components/spreadsheet" },
                new TextRun { Text = " is kept separately." },
            ],
        })
        .Add(DocumentBlock.Heading(2, "Why now"))
        .Add(DocumentBlock.ListItem("A question waits eleven hours on average, and most of that is spent finding the right person."))
        .Add(DocumentBlock.ListItem("Two of the three tools come up for renewal this year."))
        .Add(DocumentBlock.ListItem("The larger contract renews in May.", indent: 1))
        .Add(DocumentBlock.Heading(2, "What changes"))
        .Add(new DocumentBlock
        {
            Kind = BlockKind.Table,
            Table = DocumentTable.Of([["Channel", "Today", "After"], ["Email", "Shared mailbox", "Queue"], ["Chat", "Whoever sees it", "Queue, with a reply in chat"], ["Phone", "Notes by hand", "Ticket opened from the call"]]),
        })
        .Add(new DocumentBlock { Kind = BlockKind.Quote, Text = [new TextRun { Text = "If I have to ask where to ask, I've already lost the afternoon." }] })
        .Add(DocumentBlock.Heading(2, "Steps"))
        .Add(new DocumentBlock { Kind = BlockKind.ListItem, List = BlockList.Check, Checked = true, Text = [new TextRun { Text = "Agree on the categories" }] })
        .Add(DocumentBlock.ListItem("Move email over, and run both for two weeks", BlockList.Check))
        .Add(DocumentBlock.ListItem("Move chat and phone", BlockList.Check))
        .ToArray();
}
