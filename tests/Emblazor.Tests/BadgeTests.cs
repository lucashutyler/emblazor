namespace Emblazor.Tests;

public sealed class BadgeTests : EmblazorTestContext
{
    [Fact]
    public void A_badge_is_primary_by_default()
    {
        var badge = Render<EBadge>(p => p.AddChildContent("New"));

        var span = badge.Find("span[data-variant]");
        Assert.Equal(["e-badge", "e-badge--primary"], span.ClassList);
        Assert.Equal("primary", span.GetAttribute("data-variant"));
        Assert.Equal("New", span.TextContent);
    }

    [Theory]
    [InlineData(BadgeVariant.Secondary, "text-bg-secondary")]
    [InlineData(BadgeVariant.Outline, "border")]
    [InlineData(BadgeVariant.Success, "text-bg-success")]
    [InlineData(BadgeVariant.Warning, "text-bg-warning")]
    [InlineData(BadgeVariant.Danger, "text-bg-danger")]
    [InlineData(BadgeVariant.Info, "text-bg-info")]
    public void Each_variant_adds_its_theme_class(BadgeVariant variant, string expected)
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var badge = context.Render<EBadge>(p => p.Add(b => b.Variant, variant).AddChildContent("x"));

        Assert.Contains("badge", badge.Find("span[data-variant]").ClassList);
        Assert.Contains(expected, badge.Find("span[data-variant]").ClassList);
    }
}
