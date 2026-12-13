using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using KindlingUI.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class AutocompleteActionTests(SampleApp app)
{
    private const string PeopleSearch = "kautocomplete-search-Input-PersonId";

    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/autocomplete");
        return session;
    }

    private static string SearchTokenFor(PageSession session, string formName)
    {
        var pattern = $"""<template data-k-search-form><form[^>]*data-k-form="{Regex.Escape(formName)}".*?name="__RequestVerificationToken" value="(?<token>[^"]+)""";
        var match = Regex.Match(session.Html, pattern, RegexOptions.Singleline);
        Assert.True(match.Success, $"The page has no search form named '{formName}' in a template.");
        return match.Groups["token"].Value;
    }

    private static async Task<ActionResult> SearchAsync(PageSession session, string formName, string query, string action = "search")
    {
        var fields = new[] { ("__RequestVerificationToken", SearchTokenFor(session, formName)), ("k.action", action), ("k.query", query) };
        var response = await session.PostAsync(formName, fields, action: true, includeToken: false);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new ActionResult(response.StatusCode, JsonDocument.Parse(body).RootElement, body);
    }

    [Fact]
    public async Task A_search_runs_OnSearch_and_returns_the_options_as_compact_json()
    {
        var session = await OpenAsync();

        var result = await SearchAsync(session, PeopleSearch, "  ada ");

        Assert.True(result.Ok);
        var options = result.Data.GetProperty("options").EnumerateArray().ToList();
        Assert.NotEmpty(options);
        var people = app.Services.GetRequiredService<PeopleStore>();
        Assert.All(options, option =>
        {
            Assert.Equal(["text", "value"], option.EnumerateObject().Select(p => p.Name).Order());
            var person = people.Find(int.Parse(option.GetProperty("value").GetString()!, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(person!.Name, option.GetProperty("text").GetString());
            Assert.Contains("ada", person.Name, StringComparison.OrdinalIgnoreCase);
        });
        Assert.DoesNotContain("<", result.Body);
    }

    [Fact]
    public async Task A_query_shorter_than_MinSearchLength_never_reaches_OnSearch()
    {
        var session = await OpenAsync();

        var result = await SearchAsync(session, PeopleSearch, "   ");

        Assert.True(result.Ok);
        Assert.Empty(result.Data.GetProperty("options").EnumerateArray());
    }

    [Fact]
    public async Task A_failing_search_is_a_json_server_error()
    {
        var session = await OpenAsync();

        var result = await SearchAsync(session, "kautocomplete-search-broken", "ada");

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
        Assert.False(result.Ok);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task An_unknown_autocomplete_action_is_a_bad_request()
    {
        var session = await OpenAsync();

        var result = await SearchAsync(session, PeopleSearch, "ada", action: "delete");

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }

    [Fact]
    public async Task A_search_without_the_antiforgery_token_is_rejected()
    {
        var session = await OpenAsync();

        var response = await session.PostAsync(PeopleSearch, [("k.action", "search"), ("k.query", "ada")], action: true, includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("\"options\"", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Submitting_the_form_binds_the_chosen_values()
    {
        var session = await OpenAsync();
        var person = app.Services.GetRequiredService<PeopleStore>().Query().First();

        var result = await session.ActionAsync("kform-pick",
            ("Input.PersonId", person.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("Input.Department", "Design"), ("Input.City", "Reykjavík"));

        Assert.True(result.Ok);
        Assert.Contains($"Saved {person.Name} in Design, Reykjavík.", result.Body);
    }

    [Fact]
    public async Task Posted_values_that_do_not_convert_are_field_errors()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("kform-pick", ("Input.PersonId", "Ada"), ("Input.Department", "Marketing"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["Enter a valid value."], result.ErrorsFor("Input.PersonId"));
        Assert.Equal(["Enter a valid value."], result.ErrorsFor("Input.Department"));
    }

    [Fact]
    public async Task A_required_choice_left_empty_is_a_field_error()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("kform-pick", ("Input.PersonId", ""), ("Input.Department", "Sales"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.NotEmpty(result.ErrorsFor("Input.PersonId"));
    }

    [Fact]
    public async Task Without_javascript_a_rejected_post_re_renders_the_typed_text()
    {
        var session = await OpenAsync();

        var response = await session.PlainPostAsync("kform-pick", ("Input.PersonId", "Grace"), ("Input.Department", "Sales"));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("""name="Input.PersonId" type="text" value="Grace" """, html);
        Assert.Contains("aria-invalid=\"true\"", html);
    }

    [Fact]
    public async Task A_standalone_choice_saves_through_OnChange()
    {
        var session = await OpenAsync();

        var saved = await session.ActionAsync("kautocomplete-team", ("team", "Design"));
        var refused = await session.ActionAsync("kautocomplete-team", ("team", "PeopleOps"));

        Assert.True(saved.Ok);
        Assert.Contains("Team set to Design.", saved.Body);
        Assert.Equal(["People Ops is full."], refused.ErrorsFor("team"));
    }
}
