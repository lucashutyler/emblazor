using Emblazor;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class SpreadsheetDemo
{
    [Inject] private DocumentStore Documents { get; set; } = default!;
    [Inject] private LedgerStore Ledger { get; set; } = default!;

    private Task<IWorkbookStore> OpenBudgetAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IWorkbookStore>(Workbook.Load(Documents.Read("budget", SampleDocuments.Budget)));

    private void SaveBudget(WorkbookChanges changes) => Documents.Update("budget", SampleDocuments.Budget, stored =>
    {
        var workbook = Workbook.Load(stored);
        return changes.ApplyTo(workbook) ? workbook.ToArray() : null;
    });

    private Task<IWorkbookStore> OpenLedgerAsync(CancellationToken cancellationToken) => Task.FromResult<IWorkbookStore>(Ledger);

    private async Task SaveLedgerAsync(WorkbookChanges changes) => await changes.ApplyToAsync(Ledger);
}
