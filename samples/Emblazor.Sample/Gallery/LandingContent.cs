namespace Emblazor.Sample.Gallery;

public static class LandingContent
{
    public const string SampleCode = """
        // Program.cs
        builder.Services.AddRazorComponents();
        builder.Services.AddEmblazor(options => options.Theme = EmblazorThemes.Bootstrap);

        @* People.razor *@
        <EGrid Items="db.People" ItemKey="p => p.Id" PageSize="20" OnRowUpdated="SaveAsync">
            <EColumn Property="p => p.Name" Editable Sortable Filterable />
            <EColumn Property="p => p.Email" Editable />
            <EColumn Property="p => p.Salary" Format="C0" Sortable />
        </EGrid>

        @code {
            private async Task SaveAsync(RowUpdate<Person> update)
            {
                var person = await db.People.FindAsync(update.Key);
                update.ApplyTo(person!);
                await db.SaveChangesAsync();
            }
        }
        """;
}
