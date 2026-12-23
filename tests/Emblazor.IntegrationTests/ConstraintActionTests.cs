using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class ConstraintActionTests(SampleApp app)
{
    private static readonly (string Name, string Value)[] Valid =
    [
        ("Input.Code", "A1"),
        ("Input.Seats", "4"),
        ("Input.Price", "2.2"),
        ("Input.Start", "2030-03-01"),
        ("Input.Shift", "05:30"),
        ("Input.Agreed", "true"),
    ];

    [Fact]
    public async Task Values_within_every_constraint_reach_the_handler()
    {
        var result = await SubmitAsync(Valid);

        Assert.True(result.Ok, result.Body);
        Assert.Contains("handler ran", result.Body);
    }

    [Theory]
    [InlineData("Input.Code", "", "Required")]
    [InlineData("Input.Seats", "0", "Enter 2 or more.")]
    [InlineData("Input.Seats", "22", "Enter 20 or less.")]
    [InlineData("Input.Seats", "5", "Enter a value in steps of 2.")]
    [InlineData("Input.Price", "2", "Enter a value in steps of 0.5.")]
    [InlineData("Input.Start", "2029-12-31", "or later.")]
    [InlineData("Input.Start", "2031-01-01", "or earlier.")]
    [InlineData("Input.Shift", "12:00", "Enter a value from")]
    [InlineData("Input.Agreed", "false", "Required")]
    public async Task A_crafted_post_that_breaks_a_constraint_is_rejected(string field, string value, string error)
    {
        var result = await SubmitAsync([.. Valid.Select(v => v.Name == field ? (field, value) : v)]);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Contains(error, Assert.Single(result.ErrorsFor(field)));
        Assert.DoesNotContain("handler ran", result.Body);
    }

    [Fact]
    public async Task A_required_field_left_out_of_the_post_is_rejected()
    {
        var result = await SubmitAsync([.. Valid.Where(v => v.Name != "Input.Code")]);

        Assert.Equal(["Required"], result.ErrorsFor("Input.Code"));
    }

    [Theory]
    [InlineData("enumericfield-copies", "copies", "6")]
    [InlineData("etextfield-nickname", "nickname", "")]
    public async Task A_standalone_field_checks_its_constraints_before_saving(string form, string field, string value)
    {
        var session = app.Open();
        await session.GetAsync("/probe/constraints");

        var result = await session.ActionAsync(form, (field, value));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.NotEmpty(result.ErrorsFor(field));
        Assert.DoesNotContain("saved", result.Body);
    }

    private async Task<ActionResult> SubmitAsync((string Name, string Value)[] fields)
    {
        var session = app.Open();
        await session.GetAsync("/probe/constraints");
        return await session.ActionAsync("eform-limits", fields);
    }
}
