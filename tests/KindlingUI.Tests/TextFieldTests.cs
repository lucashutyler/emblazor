namespace KindlingUI.Tests;

public sealed class TextFieldTests : KindlingTestContext
{
    [Fact]
    public void A_field_outside_a_form_with_OnChange_saves_through_its_own_action_form()
    {
        var rendered = Render<KTextField>(p => p
            .Add(x => x.Name, "nickname")
            .Add(x => x.Label, "Nickname")
            .Add(x => x.OnChange, (ValueChange<string?> _) => { }));

        var input = rendered.Find("input[name='nickname']");
        var formId = input.GetAttribute("form");
        Assert.NotNull(formId);
        Assert.NotNull(rendered.Find($"form#{formId}"));
        Assert.Equal("field", rendered.Find("[data-k-field]").GetAttribute("data-k"));
        Assert.Contains("<noscript>", rendered.Markup);
    }

    [Fact]
    public void A_field_without_OnChange_is_a_plain_labelled_input()
    {
        var rendered = Render<KTextField>(p => p.Add(x => x.Name, "search").Add(x => x.Label, "Search").Add(x => x.Type, TextFieldType.Search));

        var input = rendered.Find("input");
        Assert.Equal("search", input.GetAttribute("type"));
        Assert.Null(input.GetAttribute("form"));
        Assert.Empty(rendered.FindAll("form"));
        Assert.Equal(input.Id, rendered.Find("label").GetAttribute("for"));
    }

    [Fact]
    public void Multiline_renders_a_textarea_with_the_requested_rows()
    {
        var textarea = Render<KTextField>(p => p.Add(x => x.Name, "bio").Add(x => x.Multiline, true).Add(x => x.Rows, 5)).Find("textarea");

        Assert.Equal("5", textarea.GetAttribute("rows"));
    }

    [Fact]
    public void Prefix_and_suffix_wrap_the_input_in_a_group()
    {
        var rendered = Render<KTextField>(p => p
            .Add(x => x.Name, "domain")
            .Add(x => x.Prefix, "https://")
            .Add(x => x.Suffix, ".example.com"));

        var group = rendered.Find("input").ParentElement!;
        Assert.Equal(["https://", ".example.com"], group.Children.Where(c => c.TagName == "SPAN").Select(c => c.TextContent));
    }

    [Fact]
    public void Disabled_and_required_are_exposed_as_attributes_and_state()
    {
        var rendered = Render<KTextField>(p => p.Add(x => x.Name, "code").Add(x => x.Disabled, true).Add(x => x.Required, true).Add(x => x.Label, "Code"));

        Assert.True(rendered.Find("input").HasAttribute("disabled"));
        Assert.True(rendered.Find("[data-k-field]").HasAttribute("data-disabled"));
        Assert.True(rendered.Find("[data-k-field]").HasAttribute("data-required"));
    }
}
