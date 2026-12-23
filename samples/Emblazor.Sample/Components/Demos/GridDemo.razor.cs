using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class GridDemo
{
    [Inject] private PeopleStore People { get; set; } = default!;
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "person")] private int? PersonId { get; set; }

    private Person? SelectedPerson => PersonId is { } id ? People.Find(id) : null;

    private Task SaveAsync(RowUpdate<Person> update)
    {
        if (People.Find((int)update.Key) is not { } person)
        {
            update.AddError("That person no longer exists.");
            return Task.CompletedTask;
        }

        if (update.TryGetValue(p => p.Name, out var name) && name!.Contains("bad", StringComparison.OrdinalIgnoreCase))
        {
            update.AddError(p => p.Name, "Names can't contain \"bad\".");
            return Task.CompletedTask;
        }

        update.ApplyTo(person);
        People.Save(person);
        return Task.CompletedTask;
    }

    private async ValueTask<EGridItemsResult<Person>> LoadPageAsync(EGridItemsRequest<Person> request)
    {
        await Task.Delay(150, request.CancellationToken);
        var query = request.ApplySorting(request.ApplyFilters(People.Query()));
        var page = query.Skip(request.StartIndex).Take(request.Count ?? 5).ToList();
        return new EGridItemsResult<Person>(page, query.Count());
    }

    private static ValueTask<EGridItemsResult<Person>> FailAsync(EGridItemsRequest<Person> request) =>
        throw new HttpRequestException("The people service returned 503.");

    private Task RunActionAsync(RowAction<Person> action)
    {
        var id = (int)action.Key;
        switch (action.Name)
        {
            case "raise" when People.Find(id) is { } person:
                person.Salary = Math.Min(person.Salary + 5000, 400000);
                People.Save(person);
                action.RefreshRow(person);
                Toasts.Success($"{person.Name} now earns {person.Salary:C0}.");
                break;
            case "remove" when People.Delete(id):
                action.RemoveRow();
                Toasts.Info("Removed from the team.");
                break;
            default:
                action.Fail("That person was already removed.");
                break;
        }

        return Task.CompletedTask;
    }

    private void SetOnCall(GridSelection selection)
    {
        var selected = selection.Keys.Cast<int>().ToHashSet();
        foreach (var person in People.Query().Take(10))
        {
            person.OnCall = selected.Contains(person.Id);
            People.Save(person);
        }

        Toasts.Info(selected.Count == 1 ? "1 person is on call." : $"{selected.Count} people are on call.");
    }

    private static string Tenure(Person person)
    {
        var years = (DateOnly.FromDateTime(DateTime.Today).DayNumber - person.HiredOn.DayNumber) / 365;
        return years == 1 ? "1 year" : $"{years} years";
    }
}
