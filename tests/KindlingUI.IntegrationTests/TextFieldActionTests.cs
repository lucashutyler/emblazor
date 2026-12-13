using System.Net;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class TextFieldActionTests(SampleApp app)
{
    [Fact]
    public async Task An_autosaving_field_runs_OnChange_and_returns_the_saved_value()
    {
        var session = app.Open();
        await session.GetAsync("/components/text-field");

        var result = await session.ActionAsync("ktextfield-nickname", ("nickname", "ember"));

        Assert.True(result.Ok);
        Assert.Equal("ember", result.Data.GetProperty("value").GetString());
        Assert.Contains("Nickname saved as ember.", result.Body);
    }

    [Fact]
    public async Task A_value_the_handler_rejects_comes_back_as_an_error_for_the_field()
    {
        var session = app.Open();
        await session.GetAsync("/components/text-field");

        var result = await session.ActionAsync("ktextfield-nickname", ("nickname", "ab"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["Use at least three characters."], result.ErrorsFor("nickname"));
    }
}
