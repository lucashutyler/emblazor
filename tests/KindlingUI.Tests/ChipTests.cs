namespace KindlingUI.Tests;

public sealed class ChipTests : KindlingTestContext
{
    [Fact]
    public void A_plain_chip_is_just_its_label()
    {
        var chip = Render<KChip>(p => p.AddChildContent("Design"));

        var root = chip.Find("[data-k-chip]");
        Assert.Equal("Design", root.TextContent.Trim());
        Assert.False(root.HasAttribute("data-k"));
        Assert.Empty(chip.FindAll("button, form"));
    }

    [Fact]
    public void A_client_only_removable_chip_waits_for_javascript()
    {
        var chip = Render<KChip>(p => p.Add(c => c.Removable, true).AddChildContent("Design"));

        Assert.Equal("chip", chip.Find("[data-k-chip]").GetAttribute("data-k"));
        var remove = chip.Find("button[data-k-chip-remove]");
        Assert.Equal("button", remove.GetAttribute("type"));
        Assert.True(remove.HasAttribute("hidden"));
        Assert.Null(remove.GetAttribute("form"));
        Assert.Empty(chip.FindAll("form"));
    }

    [Fact]
    public void The_remove_button_is_named_after_the_chip()
    {
        var chip = Render<KChip>(p => p.Add(c => c.Removable, true).AddChildContent("Design"));

        var ids = chip.Find("button").GetAttribute("aria-labelledby")!.Split(' ');
        Assert.Equal(["Remove", "Design"], ids.Select(id => chip.Find($"#{id}").TextContent));
    }

    [Fact]
    public void OnRemove_posts_the_chips_own_form_and_works_without_javascript()
    {
        var chip = Render<KChip>(p => p.Add(c => c.Name, "tag-7").Add(c => c.OnRemove, () => { }).AddChildContent("Design"));

        var remove = chip.Find("button[data-k-chip-remove]");
        Assert.Equal("submit", remove.GetAttribute("type"));
        Assert.False(remove.HasAttribute("hidden"));
        Assert.Equal("kchip-tag-7-form", remove.GetAttribute("form"));
        Assert.Equal("kchip-tag-7-form", chip.Find("form").Id);
    }
}
