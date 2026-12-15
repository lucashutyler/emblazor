using System.Net;
using System.Text.Json;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class RegionQueryTests(SampleApp app)
{
    private async Task<(HttpResponseMessage Response, JsonElement Body)> QueryAsync(string path, string region)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Emblazor-Region", region);
        var response = await app.Open().Client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;
        return (response, body);
    }

    [Fact]
    public async Task A_region_query_returns_only_that_grid_rendered_for_the_url()
    {
        var (response, body) = await QueryAsync("/probe/grid?paged.sort=-Salary&paged.page=2", "egrid-paged");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("Emblazor-Region", response.Headers.Vary);
        var region = WebUtility.HtmlDecode(body.GetProperty("regions").GetProperty("egrid-paged").GetString()!);
        Assert.StartsWith("<div", region);
        Assert.Contains("data-e-id=\"egrid-paged\"", region);
        Assert.Contains("aria-sort=\"descending\"", region);
        Assert.Matches(@"11–20 of \d+ rows", region);
        Assert.DoesNotContain("egrid-people", region);
        Assert.DoesNotContain("data-e-toasts", region);
    }

    [Fact]
    public async Task A_region_query_renders_the_stepper_at_the_step_in_the_url()
    {
        var (_, body) = await QueryAsync("/components/stepper?setup.step=2", "estepper-setup");

        var region = body.GetProperty("regions").GetProperty("estepper-setup").GetString()!;
        Assert.Contains("data-e-step=\"2\"", region);
        Assert.Contains("AddEmblazor()", region);
    }

    [Fact]
    public async Task One_region_query_returns_a_paged_list_s_region_and_its_pager_for_the_new_page()
    {
        var names = app.Services.GetRequiredService<PeopleStore>().Query().OrderBy(p => p.Name).Select(p => p.Name).ToList();

        var (response, body) = await QueryAsync("/components/pagination?page=2", "eregion-people epagination-people");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var regions = body.GetProperty("regions");
        var list = WebUtility.HtmlDecode(regions.GetProperty("eregion-people").GetString()!);
        Assert.StartsWith("<div", list);
        var shown = System.Text.RegularExpressions.Regex.Matches(list, "<li>([^<]+?) <span").Select(m => m.Groups[1].Value);
        Assert.Equal(names.Skip(6).Take(6), shown);
        var pager = regions.GetProperty("epagination-people").GetString()!;
        Assert.StartsWith("<nav", pager);
        Assert.Matches("aria-current=\"page\"[^>]*>2<", pager);
    }

    [Fact]
    public async Task A_region_query_fails_when_any_requested_component_is_missing()
    {
        var (response, body) = await QueryAsync("/components/pagination", "eregion-people eregion-nowhere");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("eregion-nowhere", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task A_region_query_for_a_component_that_is_not_on_the_page_fails_clearly()
    {
        var (response, body) = await QueryAsync("/probe/grid", "egrid-nowhere");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(body.GetProperty("ok").GetBoolean());
        Assert.Contains("egrid-nowhere", body.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("<script>")]
    [InlineData("egrid/paged")]
    [InlineData("ka kb kc kd ke kf kg kh ki")]
    public async Task A_region_query_for_something_that_is_not_a_component_id_is_rejected(string region)
    {
        var (response, body) = await QueryAsync("/probe/grid", region);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(body.GetProperty("ok").GetBoolean());
    }
}
