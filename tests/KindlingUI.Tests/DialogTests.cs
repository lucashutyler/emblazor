namespace KindlingUI.Tests;

public sealed class DialogTests : KindlingTestContext
{
    [Fact]
    public void A_dialog_is_labelled_by_its_title_and_described_by_its_description()
    {
        var dialog = Render<KDialog>(p => p
            .Add(x => x.Name, "terms")
            .Add(x => x.Title, "Terms")
            .Add(x => x.Description, "Please read them."))
            .Find("dialog");

        Assert.Equal("kdialog-terms", dialog.Id);
        Assert.Equal("Terms", dialog.QuerySelector($"#{dialog.GetAttribute("aria-labelledby")}")!.TextContent);
        Assert.Equal("Please read them.", dialog.QuerySelector($"#{dialog.GetAttribute("aria-describedby")}")!.TextContent);
        Assert.False(dialog.HasAttribute("open"));
    }

    [Fact]
    public void A_dismissible_dialog_has_a_close_button_that_uses_an_invoker_command()
    {
        var close = Render<KDialog>(p => p.Add(x => x.Name, "terms").Add(x => x.Title, "Terms"))
            .Find("button[command='close']");

        Assert.Equal("kdialog-terms", close.GetAttribute("commandfor"));
        Assert.NotNull(close.GetAttribute("aria-label"));
    }

    [Fact]
    public void A_non_dismissible_dialog_has_no_close_button()
    {
        var rendered = Render<KDialog>(p => p.Add(x => x.Name, "publish").Add(x => x.Dismissible, false));

        Assert.Empty(rendered.FindAll("button[command='close']"));
        Assert.False(rendered.Find("dialog").HasAttribute("data-k-dismissible"));
    }

    [Fact]
    public void Open_renders_the_dialog_open_and_asks_the_runtime_to_make_it_modal()
    {
        var dialog = Render<KDialog>(p => p.Add(x => x.Name, "welcome").Add(x => x.Open, true)).Find("dialog");

        Assert.True(dialog.HasAttribute("open"));
        Assert.True(dialog.HasAttribute("data-k-show-modal"));
    }

    [Fact]
    public void Body_and_footer_render_in_their_slots()
    {
        var rendered = Render<KDialog>(p => p
            .Add(x => x.Name, "invite")
            .AddChildContent("<p id='body'>Body</p>")
            .Add(x => x.Footer, "<button id='ok'>OK</button>"));

        Assert.NotNull(rendered.Find("dialog #body"));
        Assert.NotNull(rendered.Find("dialog #ok"));
    }
}
