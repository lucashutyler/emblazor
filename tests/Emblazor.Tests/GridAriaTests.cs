namespace Emblazor.Tests;

public sealed class GridAriaTests : EmblazorTestContext
{
    [Fact]
    public void An_editable_grid_renders_as_a_plain_table()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.SelectionMode, ESelectionMode.Multiple)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Editable, true))
            .AddChildContent<EColumn<Person, decimal>>(c => c.Add(x => x.Property, x => x.Salary)));

        Assert.Equal("editable", grid.Find("table").GetAttribute("data-e-grid"));
        Assert.Empty(grid.FindAll("[role=grid], [aria-multiselectable], [aria-readonly], [aria-selected], td[tabindex]"));
    }

    [Fact]
    public void A_selection_only_grid_is_left_for_the_runtime_to_mark_read_only()
    {
        var grid = Render<EGrid<Person>>(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.SelectionMode, ESelectionMode.Single)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        Assert.Equal("readonly", grid.Find("table").GetAttribute("data-e-grid"));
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
