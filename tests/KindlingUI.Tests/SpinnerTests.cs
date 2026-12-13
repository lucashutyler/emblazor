namespace KindlingUI.Tests;

public sealed class SpinnerTests : KindlingTestContext
{
    [Fact]
    public void A_spinner_is_a_status_with_a_hidden_text_label()
    {
        var spinner = Render<KSpinner>();

        var root = spinner.Find("[role=status]");
        Assert.Equal("Loading…", root.QuerySelector("[data-k-sr-only]")!.TextContent);
        Assert.Equal("true", root.QuerySelector(".k-spinner")!.GetAttribute("aria-hidden"));
    }

    [Fact]
    public void The_label_and_size_can_be_set()
    {
        var spinner = Render<KSpinner>(p => p.Add(s => s.Label, "Saving").Add(s => s.Size, SpinnerSize.Large));

        Assert.Equal("Saving", spinner.Find("[data-k-sr-only]").TextContent);
        Assert.Equal(["k-spinner", "k-spinner--lg"], spinner.Find("[aria-hidden=true]").ClassList);
    }

    [Fact]
    public void Each_theme_sizes_the_indicator_through_its_own_slot()
    {
        using var context = new KindlingTestContext(KindlingThemes.Bootstrap);

        var spinner = context.Render<KSpinner>(p => p.Add(s => s.Size, SpinnerSize.Small));

        Assert.Equal(["spinner-border", "spinner-border-sm"], spinner.Find("[aria-hidden=true]").ClassList);
    }
}
