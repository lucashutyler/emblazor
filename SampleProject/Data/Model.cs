using System.ComponentModel.DataAnnotations;

namespace SampleProject.Data;

public enum WorkStatus
{
    [Display(Name = "To do")] ToDo,
    [Display(Name = "In progress")] InProgress,
    Done,
}

public enum Priority
{
    Low,
    Normal,
    High,
}

public enum Appearance
{
    [Display(Name = "Match the system")] System,
    Light,
    Dark,
}

public sealed record Project
{
    public int Id { get; set; }

    [Required, StringLength(60, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, StringLength(60)]
    public string Client { get; set; } = "";

    [StringLength(200)]
    public string? Summary { get; set; }

    public DateOnly? Due { get; set; }
}

public sealed record WorkItem
{
    public int Id { get; set; }

    [Display(Name = "Project")]
    public int ProjectId { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Title { get; set; } = "";

    [StringLength(2000)]
    public string? Notes { get; set; }

    public WorkStatus Status { get; set; }

    public Priority Priority { get; set; } = Priority.Normal;

    public DateOnly? Due { get; set; }

    [Display(Name = "Assigned to")]
    public int? PersonId { get; set; }

    public bool IsLate(DateOnly today) => Status != WorkStatus.Done && Due < today;
}

public sealed record Person
{
    public int Id { get; set; }

    [Required, StringLength(60, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, StringLength(40)]
    public string Role { get; set; } = "";
}

public sealed record Settings
{
    [Required, StringLength(40, MinimumLength = 2), Display(Name = "Workspace name")]
    public string Name { get; set; } = "";

    public Appearance Appearance { get; set; }
}
