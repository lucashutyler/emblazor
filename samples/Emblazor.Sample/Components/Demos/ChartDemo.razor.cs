using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class ChartDemo
{
    [Inject] private PeopleStore People { get; set; } = default!;

    private IReadOnlyList<DepartmentStats> _departments = [];
    private IReadOnlyList<YearStats> _years = [];

    protected override void OnInitialized()
    {
        var people = People.Query().ToList();
        _departments = Enum.GetValues<Department>().Select(department =>
        {
            var members = people.Where(p => p.Department == department).ToList();
            var averageSalary = members.Count == 0 ? 0 : Math.Round(members.Average(p => p.Salary));
            return new DepartmentStats(OrgNode.DisplayName(department), members.Count(p => p.Active), members.Count(p => !p.Active), averageSalary);
        }).ToList();

        if (people.Count == 0)
        {
            return;
        }

        var first = people.Min(p => p.HiredOn.Year);
        var last = people.Max(p => p.HiredOn.Year);
        _years = Enumerable.Range(first, last - first + 1).Select(year =>
        {
            var hired = people.Where(p => p.HiredOn.Year == year).ToList();
            var engineering = hired.Count(p => p.Department == Department.Engineering);
            return new YearStats(year.ToString(), engineering, hired.Count - engineering, people.Count(p => p.HiredOn.Year <= year));
        }).ToList();
    }

    private sealed record DepartmentStats(string Name, int Active, int Inactive, decimal AverageSalary)
    {
        public int Headcount => Active + Inactive;
    }

    private sealed record YearStats(string Year, int Engineering, int Others, int Total);
}
