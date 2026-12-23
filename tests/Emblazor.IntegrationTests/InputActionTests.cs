using Emblazor.TestHost;
using System.Net;
using System.Text.RegularExpressions;
using Emblazor.TestHost.Pages;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed partial class InputActionTests(SampleApp app)
{
    private const string Form = "eform-inputs";

    private static readonly (string, string)[] ValidPost =
    [
        ("Input.Seats", "3"),
        ("Input.Budget", "1250.5"),
        ("Input.Start", "2026-02-01"),
        ("Input.Kickoff", "2026-02-02T10:15"),
        ("Input.Standup", "08:45"),
        ("Input.Department", "Design"),
        ("Input.Size", "M"),
        ("Input.Newsletter", "true"),
        ("Input.Newsletter", "false"),
        ("Input.Terms", "true"),
        ("Input.Terms", "false"),
        ("Input.Mentor", "true"),
        ("Input.Mentor", "false"),
        ("Input.Public", "false"),
        ("Input.Plan", "Team"),
        ("Input.Floor", "2"),
    ];

    private PeopleStore People => app.Data.People;

    private static (string, string)[] ValidPostWith(params (string Name, string Value)[] changes)
    {
        var names = changes.Select(c => c.Name).ToHashSet();
        return [.. ValidPost.Where(f => !names.Contains(f.Item1)), .. changes];
    }

    [Fact]
    public async Task A_valid_submission_binds_every_input_type()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var result = await session.ActionAsync(Form, ValidPost);

        Assert.True(result.Ok, result.Body);
        Assert.Contains("Saved 3 seats, budget 1250.5, start 2026-02-01, kickoff 2026-02-02T10:15, standup 08:45, Design, size M, newsletter True, terms True, mentor True, public False, plan Team, floor 2.", result.Body);
    }

    [Fact]
    public async Task An_unchecked_checkbox_posts_only_its_hidden_false_and_binds_false_over_a_true_default()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var result = await session.ActionAsync(Form, ValidPostWith(("Input.Newsletter", "false")));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("newsletter False", result.Body);
    }

    [Fact]
    public async Task An_unchecked_nullable_checkbox_binds_false_rather_than_null()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var result = await session.ActionAsync(Form, ValidPostWith(("Input.Mentor", "false")));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("mentor False", result.Body);
    }

    [Fact]
    public async Task Without_javascript_an_unchecked_checkbox_renders_unchecked_after_the_post()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");
        Assert.True(IsChecked(session.Html, "Input.Newsletter"));

        var response = await session.PlainPostAsync(Form, ValidPostWith(("Input.Newsletter", "false"), ("Input.Seats", "999")));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(IsChecked(html, "Input.Newsletter"));
        Assert.True(IsChecked(html, "Input.Terms"));
    }

    [Fact]
    public async Task Values_that_do_not_convert_or_were_not_offered_come_back_as_errors_by_input_name()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var result = await session.ActionAsync(Form, ValidPostWith(
            ("Input.Seats", "lots"),
            ("Input.Budget", "1,250"),
            ("Input.Start", "02/01/2026"),
            ("Input.Kickoff", "2026-02-02 10:15"),
            ("Input.Standup", "8 o'clock"),
            ("Input.Department", "Marketing"),
            ("Input.Size", "XL"),
            ("Input.Newsletter", "maybe"),
            ("Input.Plan", "1"),
            ("Input.Floor", "7")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        foreach (var field in new[] { "Seats", "Budget", "Start", "Kickoff", "Standup", "Department", "Size", "Newsletter", "Plan", "Floor" })
        {
            Assert.Equal(["Enter a valid value."], result.ErrorsFor($"Input.{field}"));
        }
    }

    [Fact]
    public async Task DataAnnotations_errors_come_back_for_each_kind_of_input()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var result = await session.ActionAsync(Form, ValidPostWith(
            ("Input.Seats", "99"),
            ("Input.Start", ""),
            ("Input.Size", ""),
            ("Input.Terms", "false")));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Single(result.ErrorsFor("Input.Seats"));
        Assert.Single(result.ErrorsFor("Input.Start"));
        Assert.Equal(["Pick a size."], result.ErrorsFor("Input.Size"));
        Assert.Equal(["Accept the terms to continue."], result.ErrorsFor("Input.Terms"));
        Assert.Empty(result.ErrorsFor("Input.Newsletter"));
    }

    [Fact]
    public async Task Without_javascript_an_invalid_form_re_renders_with_what_was_typed_and_chosen()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var response = await session.PlainPostAsync(Form, ValidPostWith(("Input.Seats", "lots"), ("Input.Size", "S"), ("Input.Plan", "Enterprise")));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var seats = InputTag(html, "Input.Seats");
        Assert.Contains("value=\"lots\"", seats);
        Assert.Contains("aria-invalid=\"true\"", seats);
        Assert.Matches("""<div[^>]*data-e-field[^>]*data-invalid""", html);
        Assert.Matches("""<option value="S" selected>Small</option>""", html);
        Assert.Matches("""<input type="radio"[^>]*name="Input.Plan" value="Enterprise" checked""", html);
    }

    [Fact]
    public async Task A_standalone_switch_saves_each_change_through_OnChange()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var on = await session.ActionAsync("eswitch-active", ("active", "true"), ("active", "false"));
        Assert.True(on.Ok, on.Body);
        Assert.True(People.Find(InputsProbe.PersonId)!.Active);

        var off = await session.ActionAsync("eswitch-active", ("active", "false"));
        Assert.True(off.Ok, off.Body);
        Assert.False(People.Find(InputsProbe.PersonId)!.Active);
        Assert.Equal("false", off.Data.GetProperty("value").GetString());
    }

    [Fact]
    public async Task Without_javascript_a_standalone_switch_saves_and_redirects_back()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        await session.ActionAsync("eswitch-active", ("active", "true"), ("active", "false"));
        var response = await session.PlainPostAsync("eswitch-active", ("active", "false"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.False(People.Find(InputsProbe.PersonId)!.Active);
    }

    [Fact]
    public async Task A_standalone_select_saves_offered_values_and_rejects_others()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var saved = await session.ActionAsync("eselect-department", ("department", "Support"));
        var unknown = await session.ActionAsync("eselect-department", ("department", "Marketing"));

        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(Department.Support, People.Find(InputsProbe.PersonId)!.Department);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unknown.Status);
        Assert.Equal(["Enter a valid value."], unknown.ErrorsFor("department"));
    }

    [Fact]
    public async Task A_value_rejected_by_OnChange_comes_back_as_the_fields_error_and_is_not_saved()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");
        await session.ActionAsync("eradiogroup-team", ("team", "Sales"));

        var result = await session.ActionAsync("eradiogroup-team", ("team", "PeopleOps"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["People Ops is full."], result.ErrorsFor("team"));
        Assert.Equal(Department.Sales, People.Find(InputsProbe.PersonId)!.Department);
    }

    [Fact]
    public async Task A_standalone_numeric_field_validates_the_range_of_its_bound_property()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var tooLow = await session.ActionAsync("enumericfield-Person-Salary", ("Person.Salary", "5"));
        var fine = await session.ActionAsync("enumericfield-Person-Salary", ("Person.Salary", "91000.50"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooLow.Status);
        Assert.Single(tooLow.ErrorsFor("Person.Salary"));
        Assert.True(fine.Ok, fine.Body);
        Assert.Equal(91000.50m, People.Find(InputsProbe.PersonId)!.Salary);
    }

    [Fact]
    public async Task A_standalone_date_field_saves_iso_dates_and_rejects_anything_else()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var invalid = await session.ActionAsync("edatefield-hired", ("hired", "2026-13-01"));
        var saved = await session.ActionAsync("edatefield-hired", ("hired", "2025-11-30"));

        Assert.Equal(["Enter a valid value."], invalid.ErrorsFor("hired"));
        Assert.True(saved.Ok, saved.Body);
        Assert.Equal(new DateOnly(2025, 11, 30), People.Find(InputsProbe.PersonId)!.HiredOn);
    }

    [Fact]
    public async Task A_standalone_checkbox_reports_true_when_any_posted_value_is_true()
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var checkedResult = await session.ActionAsync("echeckbox-remote", ("remote", "true"), ("remote", "false"));
        var uncheckedResult = await session.ActionAsync("echeckbox-remote", ("remote", "false"));

        Assert.Contains("remote is True.", checkedResult.Body);
        Assert.Contains("remote is False.", uncheckedResult.Body);
    }

    [Theory]
    [InlineData("edatetimefield-reviewed", "reviewed", "2026-03-04T16:30", "Reviewed 2026-03-04T16:30.")]
    [InlineData("etimefield-shift", "shift", "07:45", "Shift 07:45.")]
    public async Task A_standalone_date_time_or_time_field_passes_the_typed_value_to_OnChange(string form, string field, string value, string message)
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var saved = await session.ActionAsync(form, (field, value));
        var invalid = await session.ActionAsync(form, (field, "25:99"));

        Assert.True(saved.Ok, saved.Body);
        Assert.Contains(message, saved.Body);
        Assert.Equal(["Enter a valid value."], invalid.ErrorsFor(field));
    }

    [Theory]
    [InlineData("etextfield-motto", "motto", "Onward", "Motto Onward.")]
    [InlineData("enumericfield-Person-Salary", "Person.Salary", "72000", "Saved Person.Salary: 72000.")]
    [InlineData("edatefield-hired", "hired", "2025-05-06", "Saved hired:")]
    [InlineData("eselect-department", "department", "Design", "Saved department: Design.")]
    [InlineData("eradiogroup-team", "team", "Sales", "Saved team: Sales.")]
    public async Task Without_javascript_a_standalone_field_saves_and_redirects_back(string form, string field, string value, string message)
    {
        var session = app.Open();
        await session.GetAsync("/probe/inputs");

        var response = await session.PlainPostAsync(form, (field, value));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains(message, await session.GetAsync("/probe/inputs"));
    }

    private static bool IsChecked(string html, string name) => InputTag(html, name).Contains(" checked", StringComparison.Ordinal);

    private static string InputTag(string html, string name) =>
        InputPattern().Matches(html).First(m => m.Value.Contains($"name=\"{name}\"", StringComparison.Ordinal) && !m.Value.Contains("type=\"hidden\"", StringComparison.Ordinal)).Value;

    [GeneratedRegex("<input[^>]*>")]
    private static partial Regex InputPattern();
}
