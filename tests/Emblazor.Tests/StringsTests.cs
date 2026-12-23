using Emblazor.Tests.Fixtures;

namespace Emblazor.Tests;

public sealed class StringsTests : EmblazorTestContext
{
    public StringsTests() => Services.Configure<EmblazorOptions>(options => options.Strings = new()
    {
        Close = "Schließen",
        Dismiss = "Ausblenden",
        Pagination = "Seiten",
        NextPage = "Weiter",
        PageNumber = "Seite {0}",
    });

    [Fact]
    public void Overridden_strings_replace_the_built_in_text_of_a_dialog_and_an_alert()
    {
        var dialog = Render<EDialog>(p => p.Add(d => d.Name, "settings").Add(d => d.Title, "Settings"));
        var alert = Render<EAlert>(p => p.Add(a => a.Dismissible, true).AddChildContent("Careful"));

        Assert.Equal("Schließen", dialog.Find("button[command=close]").GetAttribute("aria-label"));
        Assert.Equal("Ausblenden", alert.Find("[data-e-dismiss]").GetAttribute("aria-label"));
    }

    [Fact]
    public void Overridden_strings_reach_visible_text_and_composite_formats()
    {
        var pagination = Render<EPagination>(p => p.Add(x => x.TotalItems, 30).Add(x => x.Page, 1).Add(x => x.PageSize, 10));

        Assert.Equal("Seiten", pagination.Find("nav").GetAttribute("aria-label"));
        Assert.Contains("Weiter", pagination.Markup);
        Assert.NotEmpty(pagination.FindAll("[aria-label='Seite 2']"));
        Assert.DoesNotContain("Next", pagination.Markup);
    }
}
