using System.Text.RegularExpressions;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class LayoutPageTests(SampleApp app)
{
    [Fact]
    public async Task A_button_in_a_tab_panel_that_is_not_selected_still_runs_its_action()
    {
        var session = app.Open();
        var html = await session.GetAsync("/components/tabs");
        Assert.Matches(HiddenPanelPattern("etabs-project-panel-activity"), html);

        var result = await session.ActionAsync("ebutton-refresh-activity");

        Assert.True(result.Ok);
        Assert.Contains("Activity refreshed on the server.", result.Body);
    }

    [Fact]
    public async Task The_query_string_selects_the_panel_and_the_current_link_on_the_server()
    {
        var session = app.Open();

        var tabs = await session.GetAsync("/components/tabs?project.tab=settings");
        var shell = await session.GetAsync("/components/app-shell/preview/reports/sales");

        Assert.DoesNotMatch(HiddenPanelPattern("etabs-project-panel-settings"), tabs);
        Assert.Matches(HiddenPanelPattern("etabs-project-panel-overview"), tabs);
        Assert.Matches("""<a [^>]*href="/components/app-shell/preview/reports/sales" aria-current="page">""", shell);
        Assert.Matches("""<details [^>]*open[^>]*data-active""", shell);
    }

    private static Regex HiddenPanelPattern(string id) => new($"""<div [^>]*id="{id}" data-e-tab-panel="[^"]*"[^>]*hidden""");
}
