namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class FormBindingTests(SampleApp app)
{
    [Fact]
    public async Task Values_bound_to_a_field_or_a_private_property_reach_the_handler()
    {
        var session = app.Open();
        await session.GetAsync("/probe/form-binding");

        var result = await session.ActionAsync("eform-members", ("nickname", "Lovelace"), ("age", "36"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("nickname='Lovelace' age=36", result.Body);
    }
}
