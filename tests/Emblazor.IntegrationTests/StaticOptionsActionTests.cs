using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class StaticOptionsActionTests(SampleApp app)
{
    [Theory]
    [InlineData("Bergen")]
    [InlineData("Molde")]
    [InlineData("")]
    public async Task A_form_accepts_an_option_the_current_value_or_no_choice(string city)
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("eform-trip", ("Input.City", city), ("Input.Tag", "anything"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains($"city={city} tag=anything", result.Body);
    }

    [Fact]
    public async Task A_form_rejects_a_value_that_was_never_offered()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("eform-trip", ("Input.City", "Atlantis"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.NotEmpty(result.ErrorsFor("Input.City"));
        Assert.DoesNotContain("city=", result.Body);
    }

    [Fact]
    public async Task A_standalone_field_rejects_a_value_that_was_never_offered()
    {
        var session = await OpenAsync();

        var result = await session.ActionAsync("eautocomplete-home", ("home", "Atlantis"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.DoesNotContain("saved", result.Body);
    }

    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/options");
        return session;
    }
}
