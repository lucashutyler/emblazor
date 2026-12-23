using Microsoft.AspNetCore.Components;

namespace Emblazor.Tests;

public sealed class GridServerModeTests : EmblazorTestContext
{
    private static readonly Person[] Unsorted =
        [new() { Id = 3, Name = "Alan" }, new() { Id = 1, Name = "Ada" }, new() { Id = 2, Name = "Grace" }];

    private void GoTo(string uri) => Services.GetRequiredService<NavigationManager>().NavigateTo(uri);

    private IRenderedComponent<EGrid<Person>> RenderPaged(IQueryable<Person> items, int pageSize = 2) => Render<EGrid<Person>>(p => p
        .Add(g => g.Items, items)
        .Add(g => g.ItemKey, x => x.Id)
        .Add(g => g.PageSize, pageSize)
        .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Sortable, true).Add(x => x.Filterable, true)));

    private static string[] Names(IRenderedComponent<EGrid<Person>> grid) =>
        grid.FindAll("tbody tr[data-e-key] td").Select(td => td.TextContent.Trim()).ToArray();

    [Fact]
    public void A_database_query_without_an_order_is_paged_in_key_order()
    {
        var grid = RenderPaged(new DatabaseQuery<Person>(Unsorted));

        Assert.Equal(["Ada", "Grace"], Names(grid));
    }

    [Fact]
    public void A_query_keeps_its_own_order_until_a_sort_is_chosen()
    {
        var grid = RenderPaged(new DatabaseQuery<Person>(Unsorted).OrderByDescending(p => p.Name));

        Assert.Equal(["Grace", "Alan"], Names(grid));
    }

    [Fact]
    public void Rows_in_memory_keep_the_order_they_are_in() => Assert.Equal(["Alan", "Ada"], Names(RenderPaged(Unsorted.AsQueryable())));

    [Fact]
    public void Counting_and_loading_an_async_query_never_blocks()
    {
        var query = new DatabaseQuery<Person>(Unsorted);

        var grid = RenderPaged(query);

        Assert.Contains("1–2 of 3", grid.Find("[data-e-summary]").TextContent);
        Assert.Equal(0, query.BlockingCalls);
    }

    [Fact]
    public void Paging_an_unordered_query_without_a_key_fails_with_what_to_do()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<EGrid<Person>>(p => p
            .Add(g => g.Items, new DatabaseQuery<Person>(Unsorted))
            .Add(g => g.PageSize, 2)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))));

        Assert.Contains("Set ItemKey, or order Items", error.Message);
    }

    [Fact]
    public void A_page_past_the_end_of_a_provider_shows_the_last_page()
    {
        GoTo("people?page=9");
        var starts = new List<int>();

        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.PageSize, 2)
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.ItemsProvider, request =>
            {
                starts.Add(request.StartIndex);
                return ValueTask.FromResult(new EGridItemsResult<Person>(Unsorted.Skip(request.StartIndex).Take(2).ToList(), Unsorted.Length));
            })
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        Assert.Equal(["Grace"], Names(grid));
        Assert.Contains("3–3 of 3", grid.Find("[data-e-summary]").TextContent);
        Assert.Equal([16, 2], starts);
    }

    [Fact]
    public void A_provider_can_apply_the_grids_filters_and_sort_to_a_query()
    {
        GoTo("people?sort=-Name&q.Name=a");

        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.ItemsProvider, request =>
            {
                var rows = request.ApplySorting(request.ApplyFilters(Unsorted.Append(new Person { Id = 4, Name = "Ken" }).AsQueryable())).ToList();
                return ValueTask.FromResult(new EGridItemsResult<Person>(rows, rows.Count));
            })
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Sortable, true).Add(x => x.Filterable, true)));

        Assert.Equal(["Grace", "Alan", "Ada"], Names(grid));
    }

    [Fact]
    public void Two_columns_with_one_name_fail_with_the_name()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))));

        Assert.Contains("more than one column named 'Name'", error.Message);
    }

    [Fact]
    public void A_grid_with_neither_items_nor_a_provider_fails_to_render()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<EGrid<Person>>(p => p
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))));

        Assert.Contains("Items or ItemsProvider", error.Message);
    }

    [Fact]
    public void Items_that_are_still_loading_render_an_empty_grid()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, (IQueryable<Person>?)null)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        Assert.NotEmpty(grid.FindAll("tr[data-e-empty]"));
    }
}
