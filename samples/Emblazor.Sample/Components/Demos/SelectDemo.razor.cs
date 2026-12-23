using System.ComponentModel.DataAnnotations;
using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class SelectDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;
    [Inject] private PeopleStore People { get; set; } = default!;

    private AssignmentInput Assignment { get; } = new();

    private void Assign(FormSubmission submission)
    {
        var manager = Assignment.ManagerId is { } id ? People.Find(id)?.Name : null;
        Toasts.Success($"{Assignment.Department}, managed by {manager ?? "nobody"}, with the {Assignment.Laptop} laptop.");
    }

    private void SaveTeam(ValueChange<Department> change)
    {
        if (change.Value == Department.PeopleOps)
        {
            change.Reject("People Ops isn't hiring right now.");
            return;
        }

        Toasts.Success($"Moved to {change.Value}.");
    }

    public sealed class AssignmentInput
    {
        [Display(Name = "Department")]
        public Department Department { get; set; } = Department.Engineering;

        [Display(Name = "Manager")]
        public int? ManagerId { get; set; }

        [Required(ErrorMessage = "Choose a laptop."), Display(Name = "Laptop")]
        public string? Laptop { get; set; }
    }
}
