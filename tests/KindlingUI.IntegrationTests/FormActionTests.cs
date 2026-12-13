using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class FormActionTests(SampleApp app)
{
    [Fact]
    public async Task A_valid_submission_runs_OnValidSubmit()
    {
        var session = app.Open();
        await session.GetAsync("/probe/form");

        var result = await session.ActionAsync("kform-signup", ("Input.Name", "Ada"), ("Input.Email", "ada@example.com"));

        Assert.True(result.Ok);
        Assert.Contains("Welcome, Ada!", result.Body);
    }

    [Fact]
    public async Task Invalid_values_come_back_as_errors_keyed_by_input_name()
    {
        var session = app.Open();
        await session.GetAsync("/probe/form");

        var result = await session.ActionAsync("kform-signup", ("Input.Name", "A"), ("Input.Email", "not-an-email"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.NotEmpty(result.ErrorsFor("Input.Name"));
        Assert.NotEmpty(result.ErrorsFor("Input.Email"));
    }

    [Fact]
    public async Task Errors_added_by_the_handler_are_returned_by_field()
    {
        var session = app.Open();
        await session.GetAsync("/probe/form");

        var result = await session.ActionAsync("kform-signup", ("Input.Name", "Ada"), ("Input.Email", "ada@taken.example"));

        Assert.Equal(["That email is already registered."], result.ErrorsFor("Input.Email"));
    }

    [Fact]
    public async Task Without_javascript_an_invalid_form_re_renders_with_errors_and_values()
    {
        var session = app.Open();
        await session.GetAsync("/probe/form");

        var response = await session.PlainPostAsync("kform-signup", ("Input.Name", "Grace"), ("Input.Email", "nope"));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("value=\"Grace\"", html);
        Assert.Contains("aria-invalid=\"true\"", html);
    }
}
