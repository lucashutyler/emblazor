namespace Emblazor.Tests;

public sealed class GridAriaTests : EmblazorTestContext
{
    [Fact]
    public void An_editable_multiselect_grid_says_so_and_marks_the_cells_that_cannot_be_edited()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.SelectionMode, ESelectionMode.Multiple)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Editable, true))
            .AddChildContent<EColumn<Person, decimal>>(c => c.Add(x => x.Property, x => x.Salary)));

        var table = grid.Find("table");
        Assert.Equal("true", table.GetAttribute("aria-multiselectable"));
        Assert.Null(table.GetAttribute("aria-readonly"));
        Assert.Null(grid.Find("tbody td[data-e-col='Name']").GetAttribute("aria-readonly"));
        Assert.Equal("true", grid.Find("tbody td[data-e-col='Salary']").GetAttribute("aria-readonly"));
    }

    [Fact]
    public void A_selection_only_grid_is_read_only_and_a_single_selection_is_not_multiselectable()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.SelectionMode, ESelectionMode.Single)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        var table = grid.Find("table");
        Assert.Equal("true", table.GetAttribute("aria-readonly"));
        Assert.Null(table.GetAttribute("aria-multiselectable"));
    }

    [Fact]
    public void A_resize_handle_is_a_named_focusable_separator()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ResizableColumns, true)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        var handle = grid.Find("[data-e-resize]");
        Assert.Equal("separator", handle.GetAttribute("role"));
        Assert.Equal("0", handle.GetAttribute("tabindex"));
        Assert.Equal("Resize Name", handle.GetAttribute("aria-label"));
        Assert.Equal("Name", grid.Find("th[data-e-col]").GetAttribute("aria-label"));
    }
}
