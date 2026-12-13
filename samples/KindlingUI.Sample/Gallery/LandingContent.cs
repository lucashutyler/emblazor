namespace KindlingUI.Sample.Gallery;

public static class LandingContent
{
    public const string SampleCode = """
        // Program.cs
        builder.Services.AddRazorComponents();
        builder.Services.AddKindlingUI(options => options.Theme = KindlingThemes.Bootstrap);

        @* People.razor *@
        <KGrid Items="db.People" Key="p => p.Id" PageSize="20" OnRowUpdated="SaveAsync">
            <KColumn Field="p => p.Name" Editable Sortable Filterable />
            <KColumn Field="p => p.Email" Editable />
            <KColumn Field="p => p.Salary" Format="C0" Sortable />
        </KGrid>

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
