namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class TypedKeyActionTests(SampleApp app)
{
    [Fact]
    public async Task A_grid_keyed_by_a_parsable_id_renders_it_and_accepts_it_back()
    {
        var session = app.Open();
        var page = await session.GetAsync("/probe/typed-key");

        var result = await session.ActionAsync("egrid", ("e.action", "update"), ("e.key", "T-7"), ("v.Title", "Fixed"));

        Assert.Contains("data-e-key=\"T-7\"", page);
        Assert.True(result.Ok, result.Body);
        Assert.Contains("updated ticket 7", result.Body);
    }
}
