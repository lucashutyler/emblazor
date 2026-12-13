using System.ComponentModel.DataAnnotations;

namespace KindlingUI.Tests;

public enum Status
{
    Active,
    [Display(Name = "On leave")]
    OnLeave,
}

public sealed class Person
{
    public int Id { get; set; }

    [Required, StringLength(40)]
    public string Name { get; set; } = "";

    public Status Status { get; set; }

    [Range(0, 1000)]
    public decimal Salary { get; set; }

    public DateOnly Hired { get; set; }

    public int ReadOnlyScore => Name.Length;

    public static IQueryable<Person> Many() =>
        new[]
        {
            new Person { Id = 1, Name = "Ada", Status = Status.Active, Salary = 300, Hired = new DateOnly(2020, 1, 2) },
            new Person { Id = 2, Name = "Grace", Status = Status.OnLeave, Salary = 100, Hired = new DateOnly(2019, 5, 6) },
            new Person { Id = 3, Name = "Alan", Status = Status.Active, Salary = 200, Hired = new DateOnly(2021, 7, 8) },
        }.AsQueryable();
}
