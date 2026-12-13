using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class CheckboxTests : KindlingTestContext
{
    [Fact]
    public void A_checkbox_posts_true_when_checked_and_a_hidden_false_otherwise()
    {
        var rendered = Render<ProfileForm>();

        var inputs = rendered.FindAll("input[name='Model.Newsletter']");
        Assert.Equal(["checkbox", "hidden"], inputs.Select(i => i.GetAttribute("type")));
        Assert.Equal(["true", "false"], inputs.Select(i => i.GetAttribute("value")));
        Assert.True(inputs[0].HasAttribute("checked"));
    }

    [Fact]
    public void The_label_follows_the_checkbox()
    {
        var rendered = Render<ProfileForm>();

        var checkbox = rendered.Find("input[type=checkbox][name='Model.Newsletter']");
        var label = checkbox.NextElementSibling!;
        Assert.Equal("LABEL", label.TagName);
        Assert.Equal(checkbox.Id, label.GetAttribute("for"));
        Assert.Equal("Send me the newsletter", label.TextContent.Trim());
    }

    [Fact]
    public void Required_on_a_bool_does_not_force_the_box_to_be_checked_but_the_Required_parameter_does()
    {
        var fromAttribute = Render<ProfileForm>().Find("input[type=checkbox][name='Model.Newsletter']");
        var fromParameter = Render<KCheckbox<bool>>(p => p.Add(c => c.Required, true).Add(c => c.Label, "I agree"));

        Assert.False(fromAttribute.HasAttribute("required"));
        Assert.True(fromParameter.Find("input[type=checkbox]").HasAttribute("required"));
        Assert.Equal("*", fromParameter.Find("label span[aria-hidden]").TextContent);
    }

    [Fact]
    public void A_nullable_checkbox_without_a_value_is_unchecked()
    {
        var consent = Render<ProfileForm>().Find("input[type=checkbox][name='Model.Consent']");

        Assert.False(consent.HasAttribute("checked"));
    }

    [Fact]
    public void A_disabled_checkbox_posts_nothing_at_all()
    {
        var rendered = Render<KCheckbox<bool>>(p => p.Add(c => c.Name, "pinned").Add(c => c.Value, true).Add(c => c.Disabled, true));

        Assert.All(rendered.FindAll("input[name='pinned']"), input => Assert.True(input.HasAttribute("disabled")));
    }

    [Fact]
    public void A_switch_is_a_checkbox_with_the_switch_role()
    {
        var rendered = Render<ProfileForm>();

        var alerts = rendered.Find("input[name='Model.Alerts'][type=checkbox]");
        Assert.Equal("switch", alerts.GetAttribute("role"));
        Assert.False(alerts.HasAttribute("checked"));
        Assert.NotNull(rendered.Find("input[name='Model.Alerts'][type=hidden][value=false]"));
        Assert.Equal("Alerts", rendered.Find($"label[for='{alerts.Id}']").TextContent.Trim());
    }

    [Fact]
    public void A_standalone_switch_with_OnChange_saves_through_its_own_action_form()
    {
        var rendered = Render<KSwitch>(p => p
            .Add(s => s.Name, "dark")
            .Add(s => s.Value, true)
            .Add(s => s.OnChange, (ValueChange<bool> _) => { }));

        Assert.Equal("field", rendered.Find("[data-k-field]").GetAttribute("data-k"));
        Assert.All(rendered.FindAll("input[name='dark']"), input => Assert.Equal("kswitch-dark-form", input.GetAttribute("form")));
        Assert.True(rendered.Find("input[name='dark'][type=checkbox]").HasAttribute("checked"));
    }

    [Fact]
    public void A_checkbox_binds_only_bool_or_nullable_bool()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KCheckbox<string>>());

        Assert.Contains("KCheckbox binds bool or bool?", error.Message);
    }
}
