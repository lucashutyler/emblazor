namespace Emblazor.Tests;

public sealed class SpinnerTests : EmblazorTestContext
{
    [Fact]
    public void A_spinner_is_a_status_with_a_hidden_text_label()
    {
        var spinner = Render<ESpinner>();

        var root = spinner.Find("[role=status]");
        Assert.Equal("Loading…", root.QuerySelector("[data-e-sr-only]")!.TextContent);
        Assert.Equal("true", root.QuerySelector(".e-spinner")!.GetAttribute("aria-hidden"));
    }

    [Fact]
    public void The_label_and_size_can_be_set()
    {
        var spinner = Render<ESpinner>(p => p.Add(s => s.Label, "Saving").Add(s => s.Size, SpinnerSize.Large));

        Assert.Equal("Saving", spinner.Find("[data-e-sr-only]").TextContent);
        Assert.Equal(["e-spinner", "e-spinner--lg"], spinner.Find("[aria-hidden=true]").ClassList);
    }

    [Fact]
    public void Each_theme_sizes_the_indicator_through_its_own_slot()
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var spinner = context.Render<ESpinner>(p => p.Add(s => s.Size, SpinnerSize.Small));

        Assert.Equal(["spinner-border", "spinner-border-sm"], spinner.Find("[aria-hidden=true]").ClassList);
    }
}
