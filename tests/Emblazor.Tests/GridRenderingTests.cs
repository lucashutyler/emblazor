using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Tests;

public sealed class GridRenderingTests : EmblazorTestContext
{
    private IRenderedComponent<EGrid<Person>> RenderGrid(Action<ComponentParameterCollectionBuilder<EGrid<Person>>> parameters) =>
        Render<EGrid<Person>>(parameters);

    private static IElement Row(IRenderedComponent<EGrid<Person>> grid, int key) => grid.Find($"tr[data-e-key='{key}']");

    private static string EditorMarkup(IRenderedComponent<EGrid<Person>> grid, string column) =>
        System.Text.RegularExpressions.Regex.Match(grid.Markup, $"<template data-e-editor=\"{column}\">(.*?)</template>", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value;

    [Fact]
    public void Renders_a_plain_table_with_formatted_cells()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))
            .AddChildContent<EColumn<Person, Status>>(c => c.Add(x => x.Property, x => x.Status))
            .AddChildContent<EColumn<Person, DateOnly>>(c => c.Add(x => x.Property, x => x.Hired).Add(x => x.Format, "yyyy-MM-dd")));

        Assert.Equal(["Name", "Status", "Hired"], grid.FindAll("thead th").Select(th => th.TextContent.Trim()));
        Assert.Equal(3, grid.FindAll("tbody tr").Count);
        var cells = grid.FindAll("tbody tr:nth-child(2) td").Select(td => td.TextContent.Trim());
        Assert.Equal(["Grace", "On leave", "2019-05-06"], cells);
        Assert.Null(grid.Find("table").GetAttribute("data-e-grid"));
    }

    [Fact]
    public void Sortable_columns_are_links_that_work_without_javascript()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Sortable, true)));

        var link = grid.Find("th[data-e-col='Name'] a[data-e-sort-link]");
        Assert.EndsWith("?sort=Name", link.GetAttribute("href"));
    }

    [Fact]
    public void Sort_and_filter_in_the_url_are_applied_on_the_server_for_the_first_render()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/people?sort=-Salary&q.Name=AD");

        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Filterable, true))
            .AddChildContent<EColumn<Person, decimal>>(c => c.Add(x => x.Property, x => x.Salary).Add(x => x.Sortable, true)));

        Assert.Equal(["1", "3", "2"], grid.FindAll("tbody tr[data-e-key]").Select(r => r.GetAttribute("data-e-key")!));
        Assert.Equal("descending", grid.Find("th[data-e-col='Salary']").GetAttribute("aria-sort"));
        Assert.True(Row(grid, 2).HasAttribute("hidden"));
        Assert.True(Row(grid, 3).HasAttribute("hidden"));
        Assert.False(Row(grid, 1).HasAttribute("hidden"));
        Assert.Equal("AD", grid.Find("input[data-e-filter='Name']").GetAttribute("value"));
        Assert.Equal("1 of 3 rows", grid.Find("[data-e-summary]").TextContent);
    }

    [Fact]
    public void The_filter_form_keeps_unrelated_query_values()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/people?tab=archive&page=3&sort=Name");

        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Filterable, true).Add(x => x.Sortable, true)));

        var preserved = grid.FindAll("form[data-e-filter-form] input[type=hidden]").ToDictionary(i => i.GetAttribute("name")!, i => i.GetAttribute("value"));
        Assert.Equal("archive", preserved["tab"]);
        Assert.Equal("Name", preserved["sort"]);
        Assert.False(preserved.ContainsKey("page"));
    }

    [Fact]
    public void Paging_renders_one_page_and_page_links()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/people?page=2");

        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.PageSize, 2)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        Assert.Single(grid.FindAll("tbody tr"));
        Assert.Equal("3–3 of 3 rows", grid.Find("[data-e-summary]").TextContent);
        Assert.Equal("page", grid.Find("nav a[aria-current='page']").GetAttribute("aria-current"));
        Assert.Equal("server", grid.Find("[data-e='grid']").GetAttribute("data-e-mode"));
    }

    [Fact]
    public void Editable_cells_carry_their_raw_value_and_an_editor_template_with_constraints()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.OnRowUpdated, (RowUpdate<Person> _) => { })
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Editable, true))
            .AddChildContent<EColumn<Person, decimal>>(c => c.Add(x => x.Property, x => x.Salary).Add(x => x.Editable, true).Add(x => x.Format, "C")));

        var salary = Row(grid, 1).QuerySelector("td[data-e-col='Salary']")!;
        Assert.Equal("300", salary.GetAttribute("data-e-value"));
        Assert.True(salary.HasAttribute("data-e-editable"));
        Assert.Equal("editable", grid.Find("table").GetAttribute("data-e-grid"));

        var nameEditor = EditorMarkup(grid, "Name");
        Assert.Contains("required", nameEditor);
        Assert.Contains("maxlength=\"40\"", nameEditor);
        var salaryEditor = EditorMarkup(grid, "Salary");
        Assert.Contains("type=\"number\"", salaryEditor);
        Assert.Contains("max=\"1000\"", salaryEditor);
    }

    [Fact]
    public void Enum_columns_edit_with_a_select_of_display_names()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<EColumn<Person, Status>>(c => c.Add(x => x.Property, x => x.Status).Add(x => x.Editable, true)));

        var editor = EditorMarkup(grid, "Status");
        Assert.Contains("<select", editor);
        Assert.Contains("<option value=\"OnLeave\">On leave</option>", editor);
    }

    [Fact]
    public void A_sortable_enum_column_gives_each_choice_the_sort_value_its_cell_will_have()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<EColumn<Person, Status>>(c => c.Add(x => x.Property, x => x.Status).Add(x => x.Editable, true).Add(x => x.Sortable, true)));

        Assert.Contains("<option value=\"OnLeave\" data-e-sort=\"1\">On leave</option>", EditorMarkup(grid, "Status"));
    }

    [Fact]
    public void A_number_column_with_a_standard_format_tells_its_editor_how_to_show_the_new_value()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<EColumn<Person, decimal>>(c => c.Add(x => x.Property, x => x.Salary).Add(x => x.Editable, true).Add(x => x.Format, "C0"))
            .AddChildContent<EColumn<Person, DateOnly>>(c => c.Add(x => x.Property, x => x.Hired).Add(x => x.Editable, true).Add(x => x.Format, "d")));

        var format = System.Text.RegularExpressions.Regex.Match(EditorMarkup(grid, "Salary"), "data-e-format=\"([^\"]*)\"").Groups[1].Value;
        Assert.Equal(
            """{"locale":"en-US","style":"currency","currency":"USD","minimumFractionDigits":0,"maximumFractionDigits":0}""",
            System.Net.WebUtility.HtmlDecode(format));
        Assert.DoesNotContain("data-e-format", EditorMarkup(grid, "Hired"));
    }

    [Fact]
    public void Editing_a_property_without_a_setter_fails_clearly()
    {
        var error = Assert.Throws<InvalidOperationException>(() => RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<EColumn<Person, int>>(c => c.Add(x => x.Property, x => x.ReadOnlyScore).Add(x => x.Editable, true))));

        Assert.Contains("has no public setter", error.Message);
    }

    [Fact]
    public void Editing_without_a_key_fails_clearly()
    {
        var error = Assert.Throws<InvalidOperationException>(() => RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name).Add(x => x.Editable, true))));

        Assert.Contains("needs an ItemKey", error.Message);
    }

    [Fact]
    public void Row_actions_are_submit_buttons_on_the_grid_action_form()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.Name, "staff")
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name))
            .AddChildContent<ERowAction<Person>>(a => a.Add(x => x.Name, "archive").Add(x => x.Label, "Archive").Add(x => x.Confirm, "Sure?")));

        var button = Row(grid, 2).QuerySelector("button[data-e-row-action='archive']")!;
        Assert.Equal("submit", button.GetAttribute("type"));
        Assert.Equal("egrid-staff-form", button.GetAttribute("form"));
        Assert.Equal("archive:2", button.GetAttribute("value"));
        Assert.Equal("Sure?", button.GetAttribute("data-e-confirm"));
        Assert.Equal("post", grid.Find("form#egrid-staff-form").GetAttribute("method"));
    }

    [Fact]
    public void Selection_renders_checkboxes_tied_to_the_action_form()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .Add(g => g.SelectionMode, ESelectionMode.Multiple)
            .Add(g => g.IsRowSelected, x => x.Id == 3)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        var input = Row(grid, 3).QuerySelector("input[data-e-select]")!;
        Assert.Equal("checkbox", input.GetAttribute("type"));
        Assert.True(input.HasAttribute("checked"));
        Assert.True(Row(grid, 3).HasAttribute("data-selected"));
        Assert.False(Row(grid, 1).QuerySelector("input[data-e-select]")!.HasAttribute("checked"));
    }

    [Fact]
    public void Template_columns_render_their_content_and_filter_on_their_sort_value()
    {
        var grid = RenderGrid(p => p
            .Add(g => g.Items, Person.Many())
            .Add(g => g.ItemKey, x => x.Id)
            .AddChildContent<ETemplateColumn<Person>>(c => c
                .Add(x => x.Title, "Who")
                .Add(x => x.SortBy, x => x.Name)
                .Add(x => x.Filterable, true)
                .Add(x => x.ChildContent, (RenderFragment<Person>)(person => b => b.AddMarkupContent(0, $"<b>{person.Name}</b>")))));

        var cell = Row(grid, 1).QuerySelector("td[data-e-col='Who']")!;
        Assert.Equal("<b>Ada</b>", cell.InnerHtml.Trim());
        Assert.Equal("Ada", cell.GetAttribute("data-e-text"));
    }

    [Fact]
    public void Two_unnamed_grids_on_one_page_fail_with_a_clear_message()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render(builder =>
        {
            builder.OpenComponent<EGrid<Person>>(0);
            builder.AddComponentParameter(1, nameof(EGrid<Person>.Items), Person.Many());
            builder.CloseComponent();
            builder.OpenComponent<EGrid<Person>>(2);
            builder.AddComponentParameter(3, nameof(EGrid<Person>.Items), Person.Many());
            builder.CloseComponent();
        }));

        Assert.Contains("Set a unique Name on each EGrid", error.Message);
    }

    [Fact]
    public void A_failing_query_shows_an_error_instead_of_breaking_the_page()
    {
        var failing = Person.Many().AsEnumerable().Select<Person, Person>(_ => throw new InvalidOperationException("Database down")).AsQueryable();

        var grid = RenderGrid(p => p
            .Add(g => g.Items, failing)
            .AddChildContent<EColumn<Person, string>>(c => c.Add(x => x.Property, x => x.Name)));

        Assert.Equal("The data couldn't be loaded.", grid.Find("[role=alert]").TextContent);
    }
}
