namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class OverpostingTests(SampleApp app)
{
    [Fact]
    public async Task A_value_for_a_column_that_is_not_editable_is_ignored()
    {
        var session = app.Open();
        await session.GetAsync("/probe/overpost");
        var email = app.Data.People.Find(21)!.Email;

        var result = await session.ActionAsync("egrid-directory", ("e.action", "update"), ("e.key", "21"), ("v.Name", "Renamed"), ("v.Email", "forged@example.com"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("changed: Name\"", result.Body);
        Assert.Equal("Renamed", app.Data.People.Find(21)!.Name);
        Assert.Equal(email, app.Data.People.Find(21)!.Email);
    }

    [Fact]
    public async Task A_form_binds_neither_an_undeclared_property_nor_a_disabled_field()
    {
        var session = app.Open();
        await session.GetAsync("/probe/overpost");

        var result = await session.ActionAsync("eform-account",
            ("Input.DisplayName", "Ada"), ("Input.Plan", "Enterprise"), ("Input.IsAdmin", "true"), ("IsAdmin", "true"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("name=Ada plan=Free admin=False", result.Body);
    }
}
