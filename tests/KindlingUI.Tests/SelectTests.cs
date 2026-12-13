using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class SelectTests : KindlingTestContext
{
    [Fact]
    public void An_enum_select_offers_every_value_with_its_display_name_and_selects_the_current_one()
    {
        var rendered = Render<ProfileForm>();

        var select = rendered.Find("select[name='Model.Tier']");
        var options = select.QuerySelectorAll("option");
        Assert.Equal(["Free", "Pro", "Enterprise"], options.Select(o => o.GetAttribute("value")));
        Assert.Equal(["Free", "Pro plan", "Enterprise"], options.Select(o => o.TextContent));
        Assert.Equal(["Pro"], options.Where(o => o.HasAttribute("selected")).Select(o => o.GetAttribute("value")));
        Assert.Equal("Plan", rendered.Find($"label[for='{select.Id}']").TextContent.Trim());
    }

    [Fact]
    public void Option_children_render_after_the_placeholder_with_selected_and_disabled_state()
    {
        var select = Render<ProfileForm>().Find("select[name='Model.Size']");

        var options = select.QuerySelectorAll("option");
        Assert.Equal(["", "S", "M", "L"], options.Select(o => o.GetAttribute("value")));
        Assert.Equal(["Pick a size", "Small", "Medium", "Large"], options.Select(o => o.TextContent));
        Assert.True(options[2].HasAttribute("selected"));
        Assert.True(options[3].HasAttribute("disabled"));
        Assert.True(select.HasAttribute("required"));
    }

    [Fact]
    public void The_placeholder_is_selected_while_there_is_no_value()
    {
        var select = Render<KSelect<string>>(p => p
            .Add(s => s.Placeholder, "Choose")
            .AddChildContent<KOption<string>>(o => o.Add(x => x.Value, "a").AddChildContent("A"))
            .AddChildContent<KOption<string>>(o => o.Add(x => x.Value, "b").AddChildContent("B"))).Find("select");

        Assert.Equal([""], select.QuerySelectorAll("option[selected]").Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void An_optional_nullable_select_gets_an_empty_choice_but_a_non_nullable_one_does_not()
    {
        var nullable = Render<KSelect<DayOfWeek?>>(p => p.Add(s => s.Value, DayOfWeek.Friday)).Find("select");
        var required = Render<KSelect<DayOfWeek?>>(p => p.Add(s => s.Value, DayOfWeek.Friday).Add(s => s.Required, true)).Find("select");
        var plain = Render<KSelect<DayOfWeek>>(p => p.Add(s => s.Value, DayOfWeek.Friday)).Find("select");

        Assert.Equal("", nullable.QuerySelector("option")!.GetAttribute("value"));
        Assert.Equal("Sunday", required.QuerySelector("option")!.GetAttribute("value"));
        Assert.Equal("Sunday", plain.QuerySelector("option")!.GetAttribute("value"));
        Assert.Equal("Friday", nullable.QuerySelector("option[selected]")!.GetAttribute("value"));
    }

    [Fact]
    public void Options_without_text_show_the_display_text_of_their_value()
    {
        var select = Render<KSelect<int>>(p => p
            .Add(s => s.Value, 2)
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 1))
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 2))).Find("select");

        Assert.Equal(["1", "2"], select.QuerySelectorAll("option").Select(o => o.TextContent));
        Assert.Equal("2", select.QuerySelector("option[selected]")!.GetAttribute("value"));
    }

    [Fact]
    public void Options_of_a_non_nullable_type_work_in_a_select_bound_to_its_nullable_form()
    {
        var select = Render<KSelect<int?>>(p => p
            .Add(s => s.Value, 7)
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 3).AddChildContent("Three"))
            .AddChildContent<KOption<int>>(o => o.Add(x => x.Value, 7).AddChildContent("Seven"))).Find("select");

        Assert.Equal(["", "3", "7"], select.QuerySelectorAll("option").Select(o => o.GetAttribute("value")));
        Assert.Equal("7", select.QuerySelector("option[selected]")!.GetAttribute("value"));
    }

    [Fact]
    public void An_option_outside_a_select_or_radio_group_is_an_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KOption<int>>(p => p.Add(o => o.Value, 1)));

        Assert.Contains("inside a KSelect or KRadioGroup", error.Message);
    }
}
