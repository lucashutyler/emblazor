namespace KindlingUI.Tests;

public sealed class BadgeTests : KindlingTestContext
{
    [Fact]
    public void A_badge_is_primary_by_default()
    {
        var badge = Render<KBadge>(p => p.AddChildContent("New"));

        var span = badge.Find("span");
        Assert.Equal(["k-badge", "k-badge--primary"], span.ClassList);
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
        using var context = new KindlingTestContext(KindlingThemes.Bootstrap);

        var badge = context.Render<KBadge>(p => p.Add(b => b.Variant, variant).AddChildContent("x"));

        Assert.Contains("badge", badge.Find("span").ClassList);
        Assert.Contains(expected, badge.Find("span").ClassList);
    }
}
