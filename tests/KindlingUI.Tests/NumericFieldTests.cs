using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class NumericFieldTests : KindlingTestContext
{
    [Fact]
    public void A_whole_number_field_takes_its_name_label_and_range_from_the_bound_property()
    {
        var rendered = Render<ProfileForm>();

        var age = rendered.Find("input[name='Model.Age']");
        Assert.Equal("number", age.GetAttribute("type"));
        Assert.Equal("30", age.GetAttribute("value"));
        Assert.Equal("1", age.GetAttribute("step"));
        Assert.Equal("18", age.GetAttribute("min"));
        Assert.Equal("120", age.GetAttribute("max"));
        Assert.True(age.HasAttribute("required"));
        Assert.Equal("Age", rendered.Find($"label[for='{age.Id}']").TextContent.Replace("*", "").Trim());
    }

    [Fact]
    public void A_nullable_decimal_field_allows_any_step_and_renders_null_as_empty()
    {
        var budget = Render<ProfileForm>().Find("input[name='Model.Budget']");

        Assert.Equal("any", budget.GetAttribute("step"));
        Assert.Equal("0", budget.GetAttribute("min"));
        Assert.Equal("5000", budget.GetAttribute("max"));
        Assert.False(budget.HasAttribute("value"));
        Assert.False(budget.HasAttribute("required"));
    }

    [Fact]
    public void Step_Min_and_Max_parameters_override_the_defaults_and_Range()
    {
        var input = Render<KNumericField<decimal>>(p => p
            .Add(f => f.Value, 12.5m)
            .Add(f => f.Step, 0.25)
            .Add(f => f.Min, 0.5)
            .Add(f => f.Max, 100)
            .Add(f => f.Placeholder, "0.00")).Find("input");

        Assert.Equal("12.5", input.GetAttribute("value"));
        Assert.Equal("0.25", input.GetAttribute("step"));
        Assert.Equal("0.5", input.GetAttribute("min"));
        Assert.Equal("100", input.GetAttribute("max"));
        Assert.Equal("0.00", input.GetAttribute("placeholder"));
    }

    [Fact]
    public void Prefix_and_suffix_wrap_the_input_in_a_group()
    {
        var rendered = Render<KNumericField<int>>(p => p
            .Add(f => f.Prefix, "$")
            .Add(f => f.Suffix, "per month"));

        var group = rendered.Find(".k-input-group");
        Assert.Equal(["$", "per month"], group.QuerySelectorAll(".k-input-group__addon").Select(a => a.TextContent));
        Assert.NotNull(group.QuerySelector("input[type=number]"));
    }

    [Fact]
    public void Binding_a_type_that_is_not_a_number_is_an_error()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KNumericField<string>>());

        Assert.Contains("KNumericField can't edit String", error.Message);
    }

    [Fact]
    public void A_standalone_field_with_OnChange_posts_through_its_own_action_form()
    {
        var rendered = Render<KNumericField<int>>(p => p
            .Add(f => f.Name, "quantity")
            .Add(f => f.OnChange, (ValueChange<int> _) => { }));

        var root = rendered.Find("[data-k-field]");
        Assert.Equal("field", root.GetAttribute("data-k"));
        Assert.Equal("knumericfield-quantity-form", root.GetAttribute("data-k-action-form"));
        Assert.Equal("knumericfield-quantity-form", rendered.Find("input[type=number]").GetAttribute("form"));
        Assert.NotNull(rendered.Find("form#knumericfield-quantity-form"));
        Assert.Contains("<noscript>", rendered.Markup);
    }
}
