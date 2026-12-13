using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace KindlingUI.Sample.Data;

/// <summary>A node of the sample org chart: a department, or a person in one.</summary>
public sealed record OrgNode(string Id, string Name, string? Detail = null)
{
    private const string DepartmentPrefix = "dept:";

    public IReadOnlyList<OrgNode>? Children { get; init; }

    public bool IsDepartment => Id.StartsWith(DepartmentPrefix, StringComparison.Ordinal);

    public static OrgNode ForDepartment(Department department, IReadOnlyList<OrgNode>? people = null) =>
        new(DepartmentPrefix + department, DisplayName(department), people is null ? null : $"{people.Count} people") { Children = people };

    public static OrgNode ForPerson(Person person) => new($"person:{person.Id}", person.Name, person.Email);

    /// <summary>Every department with its people, for trees that load everything up front.</summary>
    public static IReadOnlyList<OrgNode> Chart(IEnumerable<Person> people) =>
        people.GroupBy(p => p.Department)
            .OrderBy(g => g.Key)
            .Select(g => ForDepartment(g.Key, g.OrderBy(p => p.Name).Select(ForPerson).ToList()))
            .ToList();

    /// <summary>The people of the department a node key names, or nothing when the key isn't a department.</summary>
    public static IEnumerable<OrgNode> PeopleIn(PeopleStore store, object key)
    {
        if (key is not string id || !id.StartsWith(DepartmentPrefix, StringComparison.Ordinal)
            || !Enum.TryParse<Department>(id[DepartmentPrefix.Length..], out var department) || !Enum.IsDefined(department))
        {
            return [];
        }

        return store.Query().Where(p => p.Department == department).OrderBy(p => p.Name).Select(ForPerson).ToList();
    }

    public static string DisplayName(Department department) =>
        typeof(Department).GetField(department.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? department.ToString();
}
