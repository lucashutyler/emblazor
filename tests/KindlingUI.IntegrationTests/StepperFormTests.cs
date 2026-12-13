using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class StepperFormTests(SampleApp app)
{
    [Fact]
    public async Task A_valid_step_moves_to_the_next_step_carrying_its_answers_in_the_url()
    {
        var session = app.Open();
        await session.GetAsync("/components/stepper?hire.step=profile");

        var result = await session.ActionAsync("kform-hire-profile", ("_profile.Name", "Ada Lovelace"), ("_profile.Email", "ada@example.com"));

        Assert.True(result.Ok);
        var redirect = Uri.UnescapeDataString(result.Json.GetProperty("redirect").GetString()!);
        Assert.Contains("hire.step=role", redirect);
        Assert.Contains("hire.name=Ada Lovelace", redirect);
        Assert.Contains("hire.email=ada@example.com", redirect);
    }

    [Fact]
    public async Task An_invalid_step_stays_put_with_errors()
    {
        var session = app.Open();
        await session.GetAsync("/components/stepper?hire.step=profile");

        var result = await session.ActionAsync("kform-hire-profile", ("_profile.Name", "A"), ("_profile.Email", "nope"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.False(result.Json.TryGetProperty("redirect", out var redirect) && redirect.ValueKind == System.Text.Json.JsonValueKind.String);
        Assert.NotEmpty(result.ErrorsFor("_profile.Email"));
    }

    [Fact]
    public async Task Finish_validates_the_answers_carried_from_earlier_steps()
    {
        var session = app.Open();
        await session.GetAsync("/components/stepper?hire.step=confirm&hire.name=Ada&hire.email=ada@example.com");

        var result = await session.ActionAsync("kform-hire-confirm");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Contains("missing or invalid", result.Body);
    }

    [Fact]
    public async Task Finish_with_every_answer_starts_over_and_the_next_page_welcomes_the_hire()
    {
        var session = app.Open();
        await session.GetAsync("/components/stepper?hire.step=confirm&hire.name=Ada&hire.email=ada@example.com&hire.title=Engineer&hire.team=Platform");

        var result = await session.ActionAsync("kform-hire-confirm");

        Assert.True(result.Ok);
        var redirect = result.Json.GetProperty("redirect").GetString();
        Assert.DoesNotContain("hire.", redirect);
        Assert.DoesNotContain("Ada joins Platform", result.Body);
        var next = await session.GetAsync(redirect!);
        Assert.Contains("Ada joins Platform as Engineer.", next);
        Assert.DoesNotContain("Ada joins Platform", await session.GetAsync(redirect!));
    }
}
