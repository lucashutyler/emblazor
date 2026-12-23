using System.Net;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class DisabledActionTests(SampleApp app)
{
    [Theory]
    [InlineData("ebutton", "v.unused", "")]
    [InlineData("eswitch-active", "active", "true")]
    [InlineData("etextfield-title", "title", "Forged")]
    [InlineData("eautocomplete-search-city", "e.action", "search")]
    [InlineData("emenu-row", "e.item", "archive")]
    [InlineData("echip-tag", "v.unused", "")]
    public async Task A_post_for_a_disabled_control_does_not_run_its_handler(string form, string field, string value)
    {
        var session = app.Open();
        await session.GetAsync("/probe/disabled");

        var result = await session.ActionAsync(form, (field, value), ("e.query", "Oslo"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal("This control is disabled.", result.Error);
        Assert.DoesNotContain("handler ran", result.Body);
    }

    [Fact]
    public async Task A_post_for_a_read_only_field_does_not_run_its_handler()
    {
        var session = app.Open();
        await session.GetAsync("/probe/disabled");

        var result = await session.ActionAsync("etextfield-code", ("code", "Forged"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.Equal("This field is read-only.", result.Error);
        Assert.DoesNotContain("handler ran", result.Body);
    }

    [Fact]
    public async Task A_form_ignores_a_value_posted_for_a_read_only_field()
    {
        var session = app.Open();
        await session.GetAsync("/probe/disabled");

        var result = await session.ActionAsync("eform-locked", ("_locked.Code", "Forged"));

        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.Contains("code is A1", result.Body);
    }

    [Fact]
    public async Task A_post_for_a_disabled_upload_does_not_run_its_handler()
    {
        var session = app.Open();
        await session.GetAsync("/probe/disabled");
        using var content = new MultipartFormDataContent
        {
            { new StringContent("efileupload-photo"), "_handler" },
            { new StringContent(session.TokenFor("efileupload-photo")), "__RequestVerificationToken" },
            { new ByteArrayContent([1, 2, 3]), "photo", "photo.png" },
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/probe/disabled") { Content = content };
        request.Headers.Add("Emblazor-Action", "1");

        var response = await session.Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("This control is disabled.", body);
        Assert.DoesNotContain("handler ran", body);
    }
}
