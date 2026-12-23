using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class StepperFormTests(SampleApp app)
{
    private const string Start = "/components/stepper?hire.step=profile";

    private static readonly (string, string)[] Profile = [("_hire.Profile.Name", "Ada Lovelace"), ("_hire.Profile.Email", "ada@example.com")];

    private static readonly (string, string)[] Role = [("_hire.Role.Title", "Engineer"), ("_hire.Role.Team", "Platform")];

    private static async Task<string> SubmitAsync(PageSession session, string page, string form, (string, string)[] fields)
    {
        await session.GetAsync(page);
        var result = await session.ActionAsync(form, fields);
        Assert.True(result.Ok, result.Body);
        return result.Json.GetProperty("redirect").GetString()!;
    }

    [Fact]
    public async Task A_valid_step_moves_to_the_next_carrying_its_answers_where_they_cant_be_read()
    {
        var session = app.Open();

        var next = await SubmitAsync(session, Start, "eform-hire-profile", Profile);

        Assert.Contains("hire.step=role", next);
        Assert.Contains("hire.data=", next);
        Assert.DoesNotContain("Lovelace", next);
    }

    [Fact]
    public async Task Answers_reach_the_last_step_and_are_accepted_there()
    {
        var session = app.Open();
        var role = await SubmitAsync(session, Start, "eform-hire-profile", Profile);
        var confirm = await SubmitAsync(session, role, "eform-hire-role", Role);

        var page = await session.GetAsync(confirm);
        var finished = await session.ActionAsync("eform-hire-confirm");

        Assert.Contains("<dd>Ada Lovelace</dd>", page);
        Assert.Contains("<dd>Platform</dd>", page);
        Assert.True(finished.Ok, finished.Body);
        var start = finished.Json.GetProperty("redirect").GetString()!;
        Assert.DoesNotContain("hire.", start);
        Assert.Contains("Ada Lovelace joins Platform as Engineer.", await session.GetAsync(start));
    }

    [Fact]
    public async Task Without_javascript_a_valid_step_redirects_to_the_next()
    {
        var session = app.Open();
        await session.GetAsync(Start);

        var response = await session.PlainPostAsync("eform-hire-profile", Profile);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("hire.step=role", response.Headers.Location!.OriginalString);
        Assert.Contains("hire.data=", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task An_invalid_step_stays_put_with_errors()
    {
        var session = app.Open();
        await session.GetAsync(Start);

        var result = await session.ActionAsync("eform-hire-profile", ("_hire.Profile.Name", "A"), ("_hire.Profile.Email", "nope"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.False(result.Json.TryGetProperty("redirect", out var redirect) && redirect.ValueKind == System.Text.Json.JsonValueKind.String);
        Assert.NotEmpty(result.ErrorsFor("_hire.Profile.Email"));
    }

    [Fact]
    public async Task Data_that_was_tampered_with_is_ignored()
    {
        var session = app.Open();
        var role = await SubmitAsync(session, Start, "eform-hire-profile", Profile);
        var sealedAt = role.IndexOf("hire.data=", StringComparison.Ordinal) + 30;
        var tampered = role[..sealedAt] + (role[sealedAt] == 'A' ? 'B' : 'A') + role[(sealedAt + 1)..];

        var page = await session.GetAsync(tampered.Replace("hire.step=role", "hire.step=confirm", StringComparison.Ordinal));

        Assert.DoesNotContain("Ada Lovelace", page);
    }

    [Fact]
    public async Task Finish_validates_answers_that_were_skipped()
    {
        var session = app.Open();
        await session.GetAsync("/components/stepper?hire.step=confirm");

        var result = await session.ActionAsync("eform-hire-confirm");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Contains("missing or invalid", result.Body);
    }
}
