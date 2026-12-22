using System.Net;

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

    [Fact]
    public async Task An_invalid_nested_property_is_rejected_before_the_handler_runs()
    {
        var session = app.Open();
        await session.GetAsync("/probe/nested-form");

        var result = await session.ActionAsync("eform-order", ("Order.Title", "Lamp"), ("Order.Address.City", ""));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["The City field is required."], result.ErrorsFor("Order.Address.City"));
        Assert.DoesNotContain("Ordered", result.Body);
    }

    [Fact]
    public async Task A_valid_nested_property_reaches_the_handler()
    {
        var session = app.Open();
        await session.GetAsync("/probe/nested-form");

        var result = await session.ActionAsync("eform-order", ("Order.Title", "Lamp"), ("Order.Address.City", "Oslo"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("Ordered Lamp to Oslo", result.Body);
    }
}
