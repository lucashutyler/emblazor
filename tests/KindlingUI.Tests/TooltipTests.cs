namespace KindlingUI.Tests;

public sealed class TooltipTests : KindlingTestContext
{
    [Fact]
    public void The_tooltip_text_follows_its_anchor_in_the_page()
    {
        var tooltip = Render<KTooltip>(p => p
            .Add(t => t.Text, "Copies the link")
            .AddChildContent("<button type=\"button\">Copy</button>"));

        var root = tooltip.Find("[data-k=tooltip]");
        Assert.Equal("BUTTON", root.Children[0].TagName);
        var tip = root.Children[1];
        Assert.Equal("tooltip", tip.GetAttribute("role"));
        Assert.StartsWith("ktooltip-", tip.Id);
        Assert.Equal("Copies the link", tip.TextContent);
        Assert.Equal("top", tip.GetAttribute("data-placement"));
    }

    [Fact]
    public void The_tooltip_only_becomes_a_popover_with_javascript_so_css_can_reveal_it_without()
    {
        var tooltip = Render<KTooltip>(p => p.Add(t => t.Text, "Tip").AddChildContent("<a href=\"/\">Home</a>"));

        Assert.False(tooltip.Find("[role=tooltip]").HasAttribute("popover"));
    }

    [Theory]
    [InlineData(TooltipPlacement.Bottom, "bottom")]
    [InlineData(TooltipPlacement.Start, "start")]
    [InlineData(TooltipPlacement.End, "end")]
    public void Placement_is_a_data_attribute(TooltipPlacement placement, string expected)
    {
        var tooltip = Render<KTooltip>(p => p.Add(t => t.Text, "Tip").Add(t => t.Placement, placement).AddChildContent("<button>Go</button>"));

        Assert.Equal(expected, tooltip.Find("[role=tooltip]").GetAttribute("data-placement"));
    }

    [Fact]
    public void Content_renders_markup_instead_of_text()
    {
        var tooltip = Render<KTooltip>(p => p
            .Add(t => t.Content, "Press <kbd>Ctrl</kbd> + <kbd>C</kbd>")
            .AddChildContent("<button>Copy</button>"));

        Assert.Equal(2, tooltip.FindAll("[role=tooltip] kbd").Count);
    }

    [Fact]
    public void A_tooltip_needs_text_or_content()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KTooltip>(p => p.AddChildContent("<button>Go</button>")));
    }
}
