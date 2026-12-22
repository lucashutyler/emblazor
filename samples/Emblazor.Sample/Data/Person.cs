using System.ComponentModel.DataAnnotations;

namespace Emblazor.Sample.Data;

public enum Department
{
    Engineering,
    Design,
    Sales,
    Support,
    [Display(Name = "People Ops")]
    PeopleOps,
}

public sealed class Person
{
    public int Id { get; set; }

    [Required, StringLength(60, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    public Department Department { get; set; }

    [Range(30000, 400000)]
    public decimal Salary { get; set; }

    [Display(Name = "Hired")]
    public DateOnly HiredOn { get; set; }

    public bool Active { get; set; } = true;

    [Display(Name = "Next review")]
    public DateTime? NextReview { get; set; }

    [Display(Name = "On call")]
    public bool OnCall { get; set; }

    public Person Clone() => (Person)MemberwiseClone();
}
