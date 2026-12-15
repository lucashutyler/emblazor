using Emblazor;

namespace SampleProject.Data;

/// <summary>What a new workspace holds. Dates are counted from the day it's created, so the overview has something to say.</summary>
internal static class SampleData
{
    public static Workspace.Records Create()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new()
        {
            LastId = 100,
            Settings = new() { Name = "Northlight Studio" },
            People =
            [
                new() { Id = 1, Name = "Amara Osei", Email = "amara@northlight.example", Role = "Producer" },
                new() { Id = 2, Name = "Jonas Lindqvist", Email = "jonas@northlight.example", Role = "Designer" },
                new() { Id = 3, Name = "Mei Tanaka", Email = "mei@northlight.example", Role = "Developer" },
                new() { Id = 4, Name = "Rafael Duarte", Email = "rafael@northlight.example", Role = "Writer" },
            ],
            Projects =
            [
                new() { Id = 1, Name = "Harbor Museum website", Client = "Harbor Museum", Summary = "A new site with ticketing, ready for the summer exhibition.", Due = today.AddDays(45) },
                new() { Id = 2, Name = "Alder & Finch rebrand", Client = "Alder & Finch", Summary = "Name, mark and packaging for a tea company.", Due = today.AddDays(20) },
                new() { Id = 3, Name = "Field guide app", Client = "Ridgeline Trust", Summary = "An offline guide to the trails and what grows along them.", Due = today.AddDays(90) },
            ],
            Tasks =
            [
                Task(1, 1, "Interview the front desk", WorkStatus.Done, Priority.Normal, -12, 1),
                Task(2, 1, "Map the ticket purchase", WorkStatus.InProgress, Priority.High, 2, 2, "Include group bookings and member prices."),
                Task(3, 1, "Build the exhibition page", WorkStatus.ToDo, Priority.Normal, 14, 3),
                Task(4, 1, "Write the visit page", WorkStatus.InProgress, Priority.Normal, -1, 4),
                Task(5, 1, "Check contrast and keyboard use", WorkStatus.ToDo, Priority.High, 21, 3),
                Task(6, 2, "Present three directions", WorkStatus.Done, Priority.High, -8, 2),
                Task(7, 2, "Draw the final mark", WorkStatus.InProgress, Priority.High, 4, 2),
                Task(8, 2, "Proof the box labels", WorkStatus.ToDo, Priority.Normal, 11, 4),
                Task(9, 2, "Order paper samples", WorkStatus.ToDo, Priority.Low, -3, 1, "Uncoated, 300 g. Ask for recycled too."),
                Task(10, 3, "Walk the north loop with a ranger", WorkStatus.ToDo, Priority.Normal, 6, 4),
                Task(11, 3, "Choose a map format that works offline", WorkStatus.InProgress, Priority.High, 9, 3),
                Task(12, 3, "Sketch the species card", WorkStatus.ToDo, Priority.Low, null, null),
            ],
        };

        WorkItem Task(int id, int project, string title, WorkStatus status, Priority priority, int? days, int? person, string? notes = null) =>
            new() { Id = id, ProjectId = project, Title = title, Status = status, Priority = priority, Due = days is { } d ? today.AddDays(d) : null, PersonId = person, Notes = notes };
    }

    public static byte[] Brief(Project project) => new TextDocument()
        .Add(DocumentBlock.Heading(1, project.Name))
        .Add(DocumentBlock.Paragraph(project.Summary ?? "Say in a sentence or two what this project is for."))
        .Add(DocumentBlock.Heading(2, "Goals"))
        .Add(DocumentBlock.ListItem("What has to be true when this is finished?"))
        .Add(DocumentBlock.ListItem($"How will {project.Client} know it worked?"))
        .Add(DocumentBlock.Heading(2, "Before we start"))
        .Add(DocumentBlock.ListItem("Agree on who signs off", BlockList.Check))
        .Add(DocumentBlock.ListItem("Collect what already exists", BlockList.Check))
        .ToArray();

    public static byte[] Budget()
    {
        var workbook = new Workbook();
        workbook.AddSheet("Budget",
        [
            ["Work", "Days", "Day rate", "Cost"],
            ["Research", 4, 650, "=B2*C2"],
            ["Design", 12, 650, "=B3*C3"],
            ["Build", 15, 700, "=B4*C4"],
            ["Writing", 5, 550, "=B5*C5"],
            ["Total", "=SUM(B2:B5)", null, "=SUM(D2:D5)"],
        ], columns: 10);
        return workbook.ToArray();
    }
}
