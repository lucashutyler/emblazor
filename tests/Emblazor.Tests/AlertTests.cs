namespace Emblazor.Tests;

public sealed class AlertTests : EmblazorTestContext
{
    [Theory]
    [InlineData(EMessageLevel.Info, "status")]
    [InlineData(EMessageLevel.Success, "status")]
    [InlineData(EMessageLevel.Warning, "alert")]
    [InlineData(EMessageLevel.Error, "alert")]
    public void Urgent_levels_are_alerts_and_the_rest_are_status_messages(EMessageLevel level, string role)
    {
        var alert = Render<EAlert>(p => p.Add(a => a.Level, level).AddChildContent("Message"));

        Assert.Equal(role, alert.Find("[data-level]").GetAttribute("role"));
    }

    [Fact]
    public void The_level_is_a_theme_class_and_a_data_attribute()
    {
        var alert = Render<EAlert>(p => p.Add(a => a.Level, EMessageLevel.Warning).AddChildContent("Careful"));

        var root = alert.Find("[data-level]");
        Assert.Equal(["e-alert", "e-alert--warning"], root.ClassList);
        Assert.Equal("warning", root.GetAttribute("data-level"));
    }

    [Fact]
    public void Title_message_and_icon_render_in_their_slots()
    {
        var alert = Render<EAlert>(p => p
            .Add(a => a.Title, "Saved")
            .Add(a => a.Icon, "<svg></svg>")
            .AddChildContent("<p>All changes are stored.</p>"));

        Assert.Equal("Saved", alert.Find(".e-alert__title").TextContent);
        Assert.Equal("All changes are stored.", alert.Find(".e-alert__description p").TextContent);
        var icon = alert.Find(".e-alert__icon");
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.NotNull(icon.QuerySelector("svg"));
    }

    [Fact]
    public void Without_an_icon_or_title_only_the_message_renders()
    {
        var alert = Render<EAlert>(p => p.AddChildContent("Plain"));

        Assert.Empty(alert.FindAll(".e-alert__icon, .e-alert__title"));
        Assert.Empty(alert.FindAll("button"));
        Assert.False(alert.Find("[data-level]").HasAttribute("data-e"));
    }

    [Fact]
    public void A_dismissible_alert_has_a_labeled_button_that_waits_for_javascript()
    {
        var alert = Render<EAlert>(p => p.Add(a => a.Dismissible, true).AddChildContent("Bye"));

        Assert.Equal("alert", alert.Find("[data-level]").GetAttribute("data-e"));
        var dismiss = alert.Find("button[data-e-dismiss]");
        Assert.True(dismiss.HasAttribute("hidden"));
        Assert.Equal("button", dismiss.GetAttribute("type"));
        Assert.Equal("Dismiss", dismiss.GetAttribute("aria-label"));
    }
}
