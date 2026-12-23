using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class GridValidationTests(SampleApp app)
{
    private async Task<ActionResult> EditAsync(string grid, params (string Name, string Value)[] fields)
    {
        var session = app.Open();
        await session.GetAsync("/probe/grid-validation");
        return await session.ActionAsync(grid, [("e.action", "update"), ("e.key", "1"), .. fields]);
    }

    [Fact]
    public async Task Rules_on_the_whole_object_reject_the_edit_on_the_edited_cell_and_put_the_item_back()
    {
        var result = await EditAsync("egrid-bookings", ("v.Guests", "3"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["A single room takes two guests."], result.ErrorsFor("Guests"));
        Assert.Empty(result.ErrorsFor(""));
    }

    [Fact]
    public async Task A_comparison_with_the_edited_field_is_checked()
    {
        var result = await EditAsync("egrid-bookings", ("v.Email", "b@example.com"));

        Assert.Contains("Email Again", Assert.Single(result.ErrorsFor("Email")));
    }

    [Fact]
    public async Task A_property_rule_that_reads_the_object_gets_the_item()
    {
        var accepted = await EditAsync("egrid-bookings", ("v.Code", "single-2"));
        var rejected = await EditAsync("egrid-bookings", ("v.Code", "double-2"));

        Assert.True(accepted.Ok, accepted.Body);
        Assert.Equal(["The code starts with the room type."], rejected.ErrorsFor("Code"));
    }

    [Fact]
    public async Task The_original_value_the_browser_held_reaches_the_handler()
    {
        var result = await EditAsync("egrid-bookings", ("v.Guests", "1"), ("o.Guests", "2"));

        Assert.Equal(["was 2, now 1"], result.ErrorsFor(""));
    }

    [Fact]
    public async Task Values_that_only_the_item_can_check_cannot_be_read_without_applying_them()
    {
        var result = await EditAsync("egrid-unapplied", ("v.Code", "double-2"));

        Assert.Equal(HttpStatusCode.InternalServerError, result.Status);
    }
}
