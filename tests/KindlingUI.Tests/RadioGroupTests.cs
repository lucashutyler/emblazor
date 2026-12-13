using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class RadioGroupTests : KindlingTestContext
{
    [Fact]
    public void A_radio_group_is_a_fieldset_whose_legend_is_the_label()
    {
        var group = Render<ProfileForm>().Find("fieldset:has(input[name='Model.Contact'])");

        Assert.Equal("radiogroup", group.GetAttribute("role"));
        Assert.Equal("Contact me by", group.QuerySelector("legend")!.TextContent.Replace("*", "").Trim());
        Assert.Equal("true", group.GetAttribute("aria-required"));
    }

    [Fact]
    public void Enum_values_become_radios_that_share_the_bound_name()
    {
        var rendered = Render<ProfileForm>();

        var radios = rendered.FindAll("input[type=radio][name='Model.Contact']");
        Assert.Equal(["Email", "Phone"], radios.Select(r => r.GetAttribute("value")));
        Assert.All(radios, radio => Assert.True(radio.HasAttribute("required")));
        Assert.DoesNotContain(radios, radio => radio.HasAttribute("checked"));
        Assert.Equal(["Email", "Phone"], radios.Select(r => rendered.Find($"label[for='{r.Id}']").TextContent));
    }

    [Fact]
    public void Option_children_render_radios_with_checked_and_disabled_state()
    {
        var rendered = Render<KRadioGroup<int>>(p => p
            .Add(g => g.Name, "seats")
            .Add(g => g.Value, 2)
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 1).AddChildContent("One"))
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 2).AddChildContent("Two"))
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 3).Add(x => x.Disabled, true).AddChildContent("Three")));

        var radios = rendered.FindAll("input[type=radio][name=seats]");
        Assert.Equal(["2"], radios.Where(r => r.HasAttribute("checked")).Select(r => r.GetAttribute("value")));
        Assert.Equal(["3"], radios.Where(r => r.HasAttribute("disabled")).Select(r => r.GetAttribute("value")));
    }

    [Fact]
    public void A_horizontal_group_says_so_in_data_and_gets_the_horizontal_slot()
    {
        var options = Render<KRadioGroup<DayOfWeek>>(p => p.Add(g => g.Orientation, Orientation.Horizontal)).Find("[data-orientation]");

        Assert.Equal("horizontal", options.GetAttribute("data-orientation"));
        Assert.Contains("k-radio-group__options--horizontal", options.ClassList);
    }

    [Fact]
    public void Radios_of_an_unnamed_group_still_share_a_name_so_only_one_can_be_checked()
    {
        var radios = Render<KRadioGroup<DayOfWeek>>().FindAll("input[type=radio]");

        Assert.Single(radios.Select(r => r.GetAttribute("name")).Distinct());
        Assert.NotNull(radios[0].GetAttribute("name"));
    }

    [Fact]
    public void A_disabled_group_disables_its_fieldset()
    {
        var group = Render<KRadioGroup<DayOfWeek>>(p => p.Add(g => g.Disabled, true)).Find("fieldset");

        Assert.True(group.HasAttribute("disabled"));
        Assert.True(group.HasAttribute("data-disabled"));
    }
}
