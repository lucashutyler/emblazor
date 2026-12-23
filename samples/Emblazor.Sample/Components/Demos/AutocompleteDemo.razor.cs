using System.ComponentModel.DataAnnotations;
using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class AutocompleteDemo
{
    [Inject] private PeopleStore People { get; set; } = default!;
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private static readonly string[] Countries =
    [
        "Argentina", "Australia", "Austria", "Belgium", "Brazil", "Canada", "Chile", "Denmark", "Finland", "France", "Germany",
        "Iceland", "India", "Ireland", "Italy", "Japan", "Mexico", "Netherlands", "New Zealand", "Norway", "Portugal", "Spain",
        "Sweden", "Switzerland", "United Kingdom", "United States",
    ];

    private static readonly string[] Cities = ["Amsterdam", "Berlin", "Lisbon", "Paris", "São Paulo", "Zürich"];

    private static readonly Plan[] Plans = [new("solo", "Solo"), new("team", "Team"), new("org", "Organization")];

    private AssignmentInput Assignment { get; } = new();

    private void SearchPeople(AutocompleteSearch search)
    {
        var matches = People.Query()
            .Where(p => p.Name.Contains(search.Query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Name)
            .Take(10);
        foreach (var person in matches)
        {
            search.Add(person.Id, person.Name);
        }
    }

    private string? PersonName(int? id) => id is { } value ? People.Find(value)?.Name : null;

    private static void FailSearch(AutocompleteSearch search) => throw new InvalidOperationException("The directory is offline.");

    private void SaveTeam(ValueChange<Department> change)
    {
        if (change.Value == Department.PeopleOps)
        {
            change.Reject("People Ops is full.");
            return;
        }

        Toasts.Success($"Team set to {change.Value}.");
    }

    private void SavePlan(ValueChange<Plan> change) => Toasts.Success($"Plan set to {change.Value?.Name}.");

    private sealed record Plan(string Code, string Name);

    private void Assign(FormSubmission submission) =>
        Toasts.Success($"{PersonName(Assignment.PersonId)} joins {Assignment.Department} in {(string.IsNullOrEmpty(Assignment.City) ? "an undecided city" : Assignment.City)}.");

    public sealed class AssignmentInput
    {
        [Required, Display(Name = "Person")]
        public int? PersonId { get; set; }

        public Department Department { get; set; }

        public string? City { get; set; }
    }
}
