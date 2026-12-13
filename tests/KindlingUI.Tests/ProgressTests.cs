using System.Globalization;

namespace KindlingUI.Tests;

public sealed class ProgressTests : KindlingTestContext
{
    [Fact]
    public void A_value_renders_a_determinate_native_progress_with_its_label()
    {
        var progress = Render<KProgress>(p => p.Add(x => x.Value, 45).Add(x => x.Label, "Uploading"));

        var bar = progress.Find("progress");
        Assert.Equal("45", bar.GetAttribute("value"));
        Assert.Equal("100", bar.GetAttribute("max"));
        Assert.Null(bar.GetAttribute("aria-label"));
        Assert.Equal("Uploading", progress.Find($"label[for='{bar.Id}']").TextContent);
        Assert.Equal("determinate", progress.Find("[data-state]").GetAttribute("data-state"));
        Assert.Equal("45%", progress.Find(".k-progress__value").TextContent);
    }

    [Fact]
    public void Without_a_value_the_bar_is_indeterminate()
    {
        var progress = Render<KProgress>(p => p.Add(x => x.Label, "Working"));

        Assert.False(progress.Find("progress").HasAttribute("value"));
        Assert.Equal("indeterminate", progress.Find("[data-state]").GetAttribute("data-state"));
        Assert.Empty(progress.FindAll(".k-progress__value"));
    }

    [Fact]
    public void Without_a_label_the_bar_is_still_named()
    {
        var unnamed = Render<KProgress>();
        var named = Render<KProgress>(p => p.Add(x => x.AriaLabel, "Import"));

        Assert.Equal("Loading…", unnamed.Find("progress").GetAttribute("aria-label"));
        Assert.Equal("Import", named.Find("progress").GetAttribute("aria-label"));
        Assert.Empty(unnamed.FindAll("label"));
    }

    [Fact]
    public void Values_are_written_in_invariant_culture_and_clamped_to_max()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var progress = Render<KProgress>(p => p.Add(x => x.Value, 2.5).Add(x => x.Max, 4.5));
            var overflowing = Render<KProgress>(p => p.Add(x => x.Value, 250));

            Assert.Equal("2.5", progress.Find("progress").GetAttribute("value"));
            Assert.Equal("4.5", progress.Find("progress").GetAttribute("max"));
            Assert.Equal("100", overflowing.Find("progress").GetAttribute("value"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Max_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<KProgress>(p => p.Add(x => x.Max, 0)));
    }
}
