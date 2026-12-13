using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace KindlingUI.Sample.Data;

public enum WorkMode
{
    Office,
    Hybrid,
    Remote,
}

/// <summary>The onboarding form shared by the framework samples; each one lays the page out its own way.</summary>
public sealed class StarterInput
{
    [Required, StringLength(60, MinimumLength = 2)]
    public string? Name { get; set; }

    [Required, EmailAddress]
    public string? Email { get; set; }

    [Required, Display(Name = "Manager")]
    public int? ManagerId { get; set; }

    public Department Department { get; set; }

    [Required, Range(typeof(DateOnly), "2026-01-01", "2027-12-31"), Display(Name = "Start date")]
    public DateOnly? StartDate { get; set; }

    [Required, Range(30000, 400000)]
    public decimal? Salary { get; set; }

    [Display(Name = "Works from")]
    public WorkMode WorkMode { get; set; } = WorkMode.Hybrid;

    [Display(Name = "Signed contract")]
    public IFormFile? Contract { get; set; }

    [Display(Name = "Needs a laptop")]
    public bool Laptop { get; set; } = true;

    [Display(Name = "Send a welcome email")]
    public bool WelcomeEmail { get; set; } = true;
}

public sealed record DepartmentHeadcount(string Name, int Active, int Away)
{
    public static IReadOnlyList<DepartmentHeadcount> Of(IEnumerable<Person> people) =>
        people.GroupBy(p => p.Department)
            .OrderBy(g => g.Key)
            .Select(g => new DepartmentHeadcount(DisplayName(g.Key), g.Count(p => p.Active), g.Count(p => !p.Active)))
            .ToList();

    private static string DisplayName(Department department) =>
        typeof(Department).GetField(department.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? department.ToString();
}
