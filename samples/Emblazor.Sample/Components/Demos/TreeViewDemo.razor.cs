using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class TreeViewDemo
{
    [Inject] private PeopleStore People { get; set; } = default!;
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private IReadOnlyList<OrgNode> _chart = [];
    private IReadOnlyList<OrgNode> _departments = [];

    protected override void OnInitialized()
    {
        _chart = OrgNode.Chart(People.Query());
        _departments = Enum.GetValues<Department>().Select(d => OrgNode.ForDepartment(d)).ToList();
    }

    private ValueTask<IEnumerable<OrgNode>> LoadPeople(ETreeChildrenRequest request) =>
        ValueTask.FromResult(OrgNode.PeopleIn(People, request.Key));

    private void SelectionChanged(TreeSelection selection) =>
        Toasts.Info(selection.Keys.Count == 1 ? "1 node selected." : $"{selection.Keys.Count} nodes selected.");

    private void OwnerChanged(TreeSelection selection)
    {
        if (selection.Keys is [string id] && id.StartsWith("person:", StringComparison.Ordinal)
            && int.TryParse(id["person:".Length..], out var personId) && People.Find(personId) is { } person)
        {
            Toasts.Success($"{person.Name} owns the project now.");
        }
        else
        {
            Toasts.Warning("Pick a person rather than a department.");
        }
    }
}
