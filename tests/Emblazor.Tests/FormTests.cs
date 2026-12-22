using Emblazor.Tests.Fixtures;

namespace Emblazor.Tests;

public sealed class FormTests : EmblazorTestContext
{
    [Fact]
    public void A_form_is_a_named_post_form()
    {
        var form = Render<SignupForm>().Find("form");

        Assert.Equal("post", form.GetAttribute("method"));
        Assert.Equal("eform-signup-form", form.GetAttribute("id"));
        Assert.Equal("form", form.GetAttribute("data-e"));
    }

    [Fact]
    public void Fields_take_labels_names_and_native_constraints_from_the_model()
    {
        var rendered = Render<SignupForm>();

        var name = rendered.Find("input[name='Model.Name']");
        Assert.True(name.HasAttribute("required"));
        Assert.Equal("20", name.GetAttribute("maxlength"));
        Assert.Equal("2", name.GetAttribute("minlength"));
        Assert.Equal("Full name", rendered.Find($"label[for='{name.Id}']").TextContent.Replace("*", "").Trim());
        Assert.Equal("email", rendered.Find("input[name='Model.Email']").GetAttribute("type"));
    }

    [Fact]
    public void A_field_without_a_display_name_is_labelled_with_its_property_name()
    {
        var rendered = Render<SignupForm>();

        var email = rendered.Find("input[name='Model.Email']");
        Assert.Equal("Email", rendered.Find($"label[for='{email.Id}']").TextContent.Replace("*", "").Trim());
    }

    [Fact]
    public void Hints_and_errors_are_linked_to_the_input()
    {
        var rendered = Render<SignupForm>();

        var email = rendered.Find("input[name='Model.Email']");
        var describedBy = email.GetAttribute("aria-describedby")!.Split(' ');
        var hint = rendered.Find("p:not([data-e-error-for])");
        Assert.Contains(hint.Id, describedBy);
        Assert.True(rendered.Find("[data-e-error-for='Model.Email']").HasAttribute("hidden"));
    }

    [Fact]
    public void A_field_the_form_could_not_set_fails_at_render_time()
    {
        var model = new Computed();

        var error = Assert.Throws<InvalidOperationException>(() => Render<EForm>(form => form
            .Add(f => f.Model, model)
            .AddChildContent<ETextField>(field => field
                .Add(f => f.Value, model.Summary)
                .Add(f => f.ValueExpression, () => model.Summary))));

        Assert.Contains("can't set 'Summary'", error.Message);
    }

    private sealed class Computed
    {
        public string Summary => "read only";
    }
}
