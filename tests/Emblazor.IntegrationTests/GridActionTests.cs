using System.Net;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GridActionTests(SampleApp app)
{
    private const string Form = "egrid-people";

    private async Task<PageSession> OpenGridAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/grid");
        return session;
    }

    [Fact]
    public async Task An_edit_runs_OnRowUpdated_and_returns_the_formatted_cell()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "21"), ("v.Salary", "77000"));

        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.True(result.Ok);
        var cell = result.Data.GetProperty("cells").GetProperty("Salary");
        Assert.Equal("$77,000", cell.GetProperty("display").GetString());
        Assert.Equal("77000", cell.GetProperty("value").GetString());
        Assert.Equal(77000m, app.Data.People.Find(21)!.Salary);
    }

    [Fact]
    public async Task A_value_that_does_not_convert_is_rejected_per_field()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "21"), ("v.HiredOn", "not a date"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["Enter a valid value."], result.ErrorsFor("HiredOn"));
    }

    [Fact]
    public async Task DataAnnotations_on_the_property_validate_the_edit()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "21"), ("v.Salary", "5"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Contains("between 30000 and 400000", Assert.Single(result.ErrorsFor("Salary")));
    }

    [Fact]
    public async Task Errors_added_by_the_handler_reach_the_cell()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "21"), ("v.Name", "so bad"));

        Assert.Equal(["Names can't contain 'bad'."], result.ErrorsFor("Name"));
        Assert.NotEqual("so bad", app.Data.People.Find(21)!.Name);
    }

    [Fact]
    public async Task Fields_that_are_not_editable_columns_are_ignored()
    {
        var session = await OpenGridAsync();
        var before = app.Data.People.Find(22)!;

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "22"), ("v.Id", "999"), ("v.Name", before.Name + " Jr"));

        Assert.True(result.Ok);
        Assert.False(result.Data.GetProperty("cells").TryGetProperty("Id", out _));
        Assert.NotNull(app.Data.People.Find(22));
        Assert.Null(app.Data.People.Find(999));
    }

    [Fact]
    public async Task A_post_with_only_unknown_fields_is_a_bad_request()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "22"), ("v.Id", "999"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.False(result.Ok);
    }

    [Fact]
    public async Task A_key_that_does_not_convert_is_a_bad_request()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "abc"), ("v.Name", "X"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }

    [Fact]
    public async Task Editing_a_templated_column_returns_only_that_row_as_html()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "23"), ("v.Active", "true"));

        Assert.True(result.Ok);
        Assert.StartsWith("<tr ", result.Region);
        Assert.Contains("data-e-key=\"23\"", result.Region);
        Assert.Contains("data-active", result.Region);
        Assert.DoesNotContain("<table", result.Region);
    }

    [Fact]
    public async Task Action_responses_are_compact_json_not_pages()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "update"), ("e.key", "24"), ("v.Email", "someone@example.com"));

        Assert.True(result.Ok);
        Assert.DoesNotContain("<html", result.Body);
        Assert.True(result.Body.Length < 3000, $"The response was {result.Body.Length} characters.");
    }

    [Fact]
    public async Task A_row_action_can_remove_the_row()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "delete"), ("e.key", "30"));

        Assert.True(result.Ok);
        Assert.True(result.Data.GetProperty("remove").GetBoolean());
        Assert.Null(app.Data.People.Find(30));
    }

    [Fact]
    public async Task A_row_action_can_fail_with_a_message()
    {
        var session = await OpenGridAsync();
        await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "delete"), ("e.key", "31"));

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "delete"), ("e.key", "31"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal("That person was already deleted.", result.Error);
    }

    [Fact]
    public async Task Undeclared_row_actions_are_rejected()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "row"), ("e.name", "drop-table"), ("e.key", "32"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.NotNull(app.Data.People.Find(32));
    }

    [Fact]
    public async Task Row_actions_work_without_javascript_and_redirect_back()
    {
        var session = await OpenGridAsync();

        var asked = await session.PlainPostAsync(Form, ("e.row", "delete:33"));

        Assert.Contains("name=\"e.row\" value=\"delete:33\"", await asked.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.NotNull(app.Data.People.Find(33));

        var response = await session.PlainPostAsync(Form, ("e.row", "delete:33"), ("e.confirmed", "true"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/probe/grid", response.Headers.Location?.AbsolutePath);
        Assert.Null(app.Data.People.Find(33));
        var next = await session.GetAsync("/probe/grid");
        Assert.Contains("Deleted.", next);
    }

    [Fact]
    public async Task Selection_reports_every_selected_key()
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "select"), ("e.selected", "1"), ("e.selected", "2"), ("e.selected", "3"));

        Assert.True(result.Ok);
        Assert.Contains("3 selected: 1, 2, 3", result.Body);
    }

    [Theory]
    [InlineData("e.selected", "not-a-key")]
    [InlineData("e.keys", "[\"1\",\"not-a-key\"]")]
    [InlineData("e.keys", "not json")]
    public async Task A_selection_with_keys_that_do_not_convert_is_rejected_before_the_handler(string field, string value)
    {
        var session = await OpenGridAsync();

        var result = await session.ActionAsync(Form, ("e.action", "select"), (field, value));

        Assert.False(result.Ok);
        Assert.DoesNotContain(" selected:", result.Body);
    }

    [Fact]
    public async Task A_single_selection_grid_rejects_several_keys()
    {
        var session = app.Open();
        await session.GetAsync("/probe/grid-lab");

        var one = await session.ActionAsync("egrid-single", ("e.action", "select"), ("e.selected", "1"));
        var several = await session.ActionAsync("egrid-single", ("e.action", "select"), ("e.selected", "1"), ("e.selected", "2"));

        Assert.Contains("1 selected: 1", one.Body);
        Assert.False(several.Ok);
        Assert.DoesNotContain("2 selected", several.Body);
    }

    [Fact]
    public async Task Without_javascript_the_selection_posts_as_a_form_and_comes_back()
    {
        var session = await OpenGridAsync();

        var response = await session.PlainPostAsync(Form, ("e.action", "select"), ("e.selected", "1"), ("e.selected", "2"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("2 selected: 1, 2", await session.GetAsync("/probe/grid"));
    }

    [Fact]
    public async Task Actions_without_a_valid_antiforgery_token_are_rejected()
    {
        var session = await OpenGridAsync();

        var response = await session.PostAsync(Form, [("e.action", "update"), ("e.key", "25"), ("v.Name", "Forged")], action: true, includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotEqual("Forged", app.Data.People.Find(25)!.Name);
    }

    [Fact]
    public async Task Action_requests_never_load_the_grid_data()
    {
        var probe = app.Data.Enumeration;
        var session = app.Open();
        await session.GetAsync("/probe/enumeration");
        var before = probe.Count;

        var result = await session.ActionAsync("egrid-tracked", ("e.action", "update"), ("e.key", "40"), ("v.Name", "Tracked"));

        Assert.True(result.Ok);
        Assert.Equal(before, probe.Count);
    }

    [Fact]
    public async Task Paged_grids_sort_filter_and_page_on_the_server_through_the_query_string()
    {
        var session = app.Open();

        var html = WebUtility.HtmlDecode(await session.GetAsync("/probe/grid?paged.sort=-Salary&paged.page=2"));

        Assert.Contains("aria-sort=\"descending\"", html);
        Assert.Matches(@"11–20 of \d+ rows", html);
    }
}
