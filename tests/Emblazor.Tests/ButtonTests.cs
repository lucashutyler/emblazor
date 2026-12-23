namespace Emblazor.Tests;

public sealed class ButtonTests : EmblazorTestContext
{
    [Fact]
    public void A_button_with_OnClick_submits_its_own_action_form()
    {
        var button = Render<EButton>(p => p
            .Add(b => b.Name, "save")
            .Add(b => b.OnClick, () => { })
            .AddChildContent("Save"));

        var element = button.Find("button");
        Assert.Equal("submit", element.GetAttribute("type"));
        Assert.Equal("ebutton-save-form", element.GetAttribute("form"));
        Assert.NotNull(button.Find("form#ebutton-save-form[method=post]"));
    }

    [Fact]
    public void A_plain_button_has_no_form()
    {
        var button = Render<EButton>(p => p.AddChildContent("Close"));

        Assert.Equal("button", button.Find("button").GetAttribute("type"));
        Assert.Empty(button.FindAll("form"));
    }

    [Fact]
    public void Href_renders_a_link_styled_as_a_button()
    {
        var button = Render<EButton>(p => p.Add(b => b.Href, "/docs").AddChildContent("Docs"));

        Assert.Equal("/docs", button.Find("a").GetAttribute("href"));
    }

    [Fact]
    public void A_disabled_link_has_no_href()
    {
        var button = Render<EButton>(p => p.Add(b => b.Href, "/docs").Add(b => b.Disabled, true).AddChildContent("Docs"));

        Assert.Null(button.Find("a").GetAttribute("href"));
        Assert.Equal("true", button.Find("a").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Opening_a_dialog_uses_invoker_commands()
    {
        var button = Render<EButton>(p => p.Add(b => b.OpenDialog, "settings").AddChildContent("Settings"));

        Assert.Equal("edialog-settings", button.Find("button").GetAttribute("commandfor"));
        Assert.Equal("show-modal", button.Find("button").GetAttribute("command"));
    }

    [Fact]
    public void Invalid_names_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Render<EButton>(p => p.Add(b => b.Name, "has space").Add(b => b.OnClick, () => { })));
    }

    [Fact]
    public void An_action_form_inside_an_EForm_is_rendered_after_it()
    {
        var form = Render<EForm>(p => p
            .Add(f => f.Model, new object())
            .AddChildContent<EButton>(b => b.Add(x => x.Name, "delete").Add(x => x.OnClick, () => { }).AddChildContent("Delete")));

        Assert.Empty(form.FindAll("form form"));
        Assert.Equal("ebutton-delete-form", form.Find("form[data-e=form] button").GetAttribute("form"));
        Assert.NotNull(form.Find("form[data-e=form] ~ object > form#ebutton-delete-form"));
    }
}
