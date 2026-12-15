using System.Net;
using System.Text.RegularExpressions;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class TreeViewActionTests(SampleApp app)
{
    private const string Form = "etree-org";

    private async Task<PageSession> OpenTreeAsync()
    {
        var session = app.Open();
        await session.GetAsync("/probe/tree");
        return session;
    }

    private string[] NamesIn(Department department) =>
        app.Services.GetRequiredService<PeopleStore>().Query().Where(p => p.Department == department).Select(p => p.Name).ToArray();

    [Fact]
    public async Task Expanding_a_node_returns_only_its_children_rendered_one_level_down()
    {
        var session = await OpenTreeAsync();

        var result = await session.ActionAsync(Form, ("e.action", "expand"), ("e.key", "dept:Design"), ("e.level", "1"));

        Assert.Equal(HttpStatusCode.OK, result.Status);
        var region = WebUtility.HtmlDecode(result.Region!);
        Assert.StartsWith("<ul role=\"group\"", region);
        Assert.DoesNotContain("role=\"tree\"", region);
        Assert.DoesNotContain("dept:", region);
        Assert.DoesNotContain("<form", region);
        Assert.All(Regex.Matches(region, "aria-level=\"(\\d+)\"").Select(m => m.Groups[1].Value), level => Assert.Equal("2", level));
        var designers = NamesIn(Department.Design);
        Assert.NotEmpty(designers);
        Assert.All(designers, name => Assert.Contains(name, region));
        Assert.Equal(designers.Length, Regex.Matches(region, "role=\"treeitem\"").Count);
        Assert.Contains("name=\"e.selected\"", region);
    }

    [Fact]
    public async Task Expanding_never_loads_the_root_items()
    {
        var probe = app.Services.GetRequiredService<EnumerationProbe>();
        var session = await OpenTreeAsync();
        var before = probe.Count;

        var result = await session.ActionAsync(Form, ("e.action", "expand"), ("e.key", "dept:Sales"), ("e.level", "1"));

        Assert.True(result.Ok);
        Assert.NotNull(result.Region);
        Assert.Equal(before, probe.Count);
    }

    [Theory]
    [InlineData("", "1")]
    [InlineData("dept:Sales", "0")]
    [InlineData("dept:Sales", "64")]
    [InlineData("dept:Sales", "two")]
    public async Task Expanding_with_a_missing_key_or_bad_level_is_rejected(string key, string level)
    {
        var session = await OpenTreeAsync();

        var result = await session.ActionAsync(Form, ("e.action", "expand"), ("e.key", key), ("e.level", level));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.False(result.Ok);
        Assert.Null(result.Region);
    }

    [Fact]
    public async Task An_unknown_action_is_rejected()
    {
        var session = await OpenTreeAsync();

        var result = await session.ActionAsync(Form, ("e.action", "delete"), ("e.key", "dept:Sales"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
    }

    [Fact]
    public async Task Expanding_requires_the_antiforgery_token()
    {
        var session = await OpenTreeAsync();

        var response = await session.PostAsync(Form, [("e.action", "expand"), ("e.key", "dept:Sales"), ("e.level", "1")], action: true, includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Selection_changes_reach_OnSelectionChanged_with_every_selected_key()
    {
        var session = await OpenTreeAsync();

        var result = await session.ActionAsync(Form, ("e.action", "select"), ("e.selected", "dept:Sales"), ("e.selected", "person:3"));

        Assert.True(result.Ok);
        Assert.Contains("Selected: dept:Sales, person:3", result.Body);
    }

    [Fact]
    public async Task A_single_selection_tree_rejects_several_keys()
    {
        var session = await OpenTreeAsync();

        var result = await session.ActionAsync("etree-single", ("e.action", "select"), ("e.selected", "dept:Sales"), ("e.selected", "dept:Design"));

        Assert.Equal(HttpStatusCode.BadRequest, result.Status);
        Assert.DoesNotContain("Selected:", result.Body);
    }

    [Fact]
    public async Task Without_javascript_nodes_named_in_the_url_render_open_with_their_children()
    {
        var session = app.Open();

        var html = WebUtility.HtmlDecode(await session.GetAsync("/probe/tree?org.open=dept:Support"));

        var support = Regex.Match(html, "<li role=\"treeitem\"[^>]*data-e-key=\"dept:Support\"[^>]*>\\s*<details[^>]*>").Value;
        Assert.Contains("aria-expanded=\"true\"", support);
        Assert.Contains(" open", support);
        Assert.All(NamesIn(Department.Support), name => Assert.Contains(name, html));
        Assert.Contains("?org.open=dept:Support&org.open=dept:Sales", Uri.UnescapeDataString(html));
    }

    [Fact]
    public async Task Without_javascript_the_selection_posts_as_a_form_and_comes_back()
    {
        var session = await OpenTreeAsync();

        var response = await session.PlainPostAsync(Form, ("e.action", "select"), ("e.selected", "person:5"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("Selected: person:5", await session.GetAsync("/probe/tree"));
    }
}
