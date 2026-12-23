using Emblazor.Tests.Fixtures;

namespace Emblazor.Tests;

public sealed class AutocompleteTests : EmblazorTestContext
{
    private static readonly string[] Countries = ["France", "Germany", "Norway"];

    private enum Size
    {
        Small,
        [System.ComponentModel.DataAnnotations.Display(Name = "Extra large")]
        ExtraLarge,
    }

    [Fact]
    public void A_static_list_works_without_javascript_as_a_native_select()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Label, "Country")
            .Add(a => a.Options, Countries)
            .Add(a => a.Value, "Germany"));

        var select = rendered.Find("select[data-e-fallback]");
        Assert.Equal("country", select.GetAttribute("name"));
        Assert.Equal(["", "France", "Germany", "Norway"], select.QuerySelectorAll("option").Select(o => o.GetAttribute("value") ?? ""));
        Assert.True(select.QuerySelector("option[value='Germany']")!.HasAttribute("selected"));
        Assert.Equal(select.Id, rendered.Find("label").GetAttribute("for"));
    }

    [Fact]
    public void The_combobox_follows_the_aria_pattern_and_waits_for_javascript()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Label, "Country")
            .Add(a => a.Options, Countries)
            .Add(a => a.Value, "Norway"));

        var combobox = rendered.Find("[role=combobox]");
        Assert.True(combobox.HasAttribute("hidden"));
        Assert.Equal("list", combobox.GetAttribute("aria-autocomplete"));
        Assert.Equal("false", combobox.GetAttribute("aria-expanded"));
        Assert.Equal("Norway", combobox.GetAttribute("value"));
        Assert.Null(combobox.GetAttribute("name"));

        var listbox = rendered.Find($"#{combobox.GetAttribute("aria-controls")}");
        Assert.Equal("listbox", listbox.GetAttribute("role"));
        Assert.Equal(rendered.Find("label").Id, listbox.GetAttribute("aria-labelledby"));
        Assert.Equal("manual", listbox.ParentElement!.GetAttribute("popover"));
        var options = listbox.QuerySelectorAll("[role=option]");
        Assert.Equal(Countries, options.Select(o => o.TextContent));
        Assert.Equal(["Norway"], options.Where(o => o.HasAttribute("data-selected")).Select(o => o.GetAttribute("data-value")));
    }

    [Fact]
    public void The_value_posts_from_a_hidden_input_that_stays_disabled_until_javascript_enables_it()
    {
        var rendered = Render<EAutocomplete<Size>>(p => p
            .Add(a => a.Name, "size")
            .Add(a => a.Options, Enum.GetValues<Size>())
            .Add(a => a.Value, Size.ExtraLarge));

        var holder = rendered.Find("[data-e-value]");
        Assert.Equal("size", holder.GetAttribute("name"));
        Assert.Equal("ExtraLarge", holder.GetAttribute("value"));
        Assert.True(holder.HasAttribute("disabled"));
        Assert.True(holder.HasAttribute("data-e-sr-only"));
        Assert.Equal("true", holder.GetAttribute("aria-hidden"));
        Assert.Equal("Extra large", rendered.Find("[role=combobox]").GetAttribute("value"));
    }

    [Fact]
    public void OptionText_supplies_the_text_for_each_value()
    {
        var rendered = Render<EAutocomplete<int>>(p => p
            .Add(a => a.Name, "level")
            .Add(a => a.Options, [1, 2, 3])
            .Add(a => a.OptionText, level => $"Level {level}")
            .Add(a => a.Value, 2));

        Assert.Equal(["Level 1", "Level 2", "Level 3"], rendered.FindAll("[role=option]").Select(o => o.TextContent));
        Assert.Equal("Level 2", rendered.Find("[role=combobox]").GetAttribute("value"));
    }

    [Fact]
    public void A_value_missing_from_the_options_still_round_trips_through_the_select()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Options, Countries)
            .Add(a => a.Value, "Peru"));

        Assert.True(rendered.Find("select option[value='Peru']").HasAttribute("selected"));
    }

    [Fact]
    public void AllowCustomValue_falls_back_to_a_text_input_with_suggestions()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "city")
            .Add(a => a.Options, Countries)
            .Add(a => a.AllowCustomValue, true)
            .Add(a => a.Value, "Atlantis"));

        var input = rendered.Find("input[data-e-fallback]");
        Assert.Equal("Atlantis", input.GetAttribute("value"));
        Assert.Equal(Countries, rendered.Find($"datalist#{input.GetAttribute("list")}").QuerySelectorAll("option").Select(o => o.GetAttribute("value")));
        Assert.True(rendered.Find("[data-e=autocomplete]").HasAttribute("data-e-allow-custom"));
    }

    [Fact]
    public void A_server_search_falls_back_to_a_text_input_and_renders_no_options()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "person")
            .Add(a => a.OnSearch, (AutocompleteSearch _) => { }));

        Assert.Equal("text", rendered.Find("input[data-e-fallback]").GetAttribute("type"));
        Assert.Equal("person", rendered.Find("input[data-e-fallback]").GetAttribute("name"));
        Assert.Equal("server", rendered.Find("[data-e=autocomplete]").GetAttribute("data-e-mode"));
        Assert.Empty(rendered.FindAll("[data-e-listbox] [role=option]"));
        Assert.Empty(rendered.FindAll("select"));
    }

    [Fact]
    public void The_search_form_sits_in_a_template_so_a_field_inside_a_form_never_nests_forms()
    {
        var rendered = Render<PickerForm>();

        Assert.Single(rendered.FindAll("form"));
        Assert.Contains(
            """<template data-e-search-form><form method="post" id="eautocomplete-search-Model-OwnerId-form" data-e-form="eautocomplete-search-Model-OwnerId" hidden""",
            rendered.Markup);
    }

    [Fact]
    public void Inside_a_form_the_field_takes_its_name_label_and_text_from_the_model()
    {
        var rendered = Render<PickerForm>(p => p.Add(f => f.Model, new PickerForm.Picker { OwnerId = 7 }));

        var root = rendered.Find("[data-e=autocomplete]");
        Assert.Equal("Model.OwnerId", root.QuerySelector("[data-e-value]")!.GetAttribute("name"));
        Assert.Equal("7", root.QuerySelector("[data-e-value]")!.GetAttribute("value"));
        Assert.Equal("Grace Hopper", root.QuerySelector("[role=combobox]")!.GetAttribute("value"));
        Assert.False(root.QuerySelector("[role=combobox]")!.HasAttribute("required"), "A hidden required control would block the form without JavaScript.");
        Assert.Equal("Owner", root.QuerySelector("label")!.TextContent.Replace("*", "").Trim());
        Assert.True(root.HasAttribute("data-required"));
    }

    [Fact]
    public void Disabled_disables_every_control()
    {
        var rendered = Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Options, Countries)
            .Add(a => a.Disabled, true));

        Assert.True(rendered.Find("[data-e=autocomplete]").HasAttribute("data-disabled"));
        Assert.True(rendered.Find("select").HasAttribute("disabled"));
        Assert.True(rendered.Find("[role=combobox]").HasAttribute("disabled"));
    }

    [Fact]
    public void Options_and_OnSearch_together_are_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Options, Countries)
            .Add(a => a.OnSearch, (AutocompleteSearch _) => { })));
    }

    [Fact]
    public void Search_results_must_be_of_the_field_value_type()
    {
        var search = new AutocompleteSearch("ada", typeof(int?), value => value.ToString());

        search.Add(7, "Ada");

        Assert.Throws<ArgumentException>(() => search.Add("7", "Ada"));
        Assert.Equal([new AutocompleteOption("7", "Ada")], search.Options);
    }

    [Fact]
    public void Theme_slots_reach_every_part()
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var rendered = context.Render<EAutocomplete<string>>(p => p
            .Add(a => a.Name, "country")
            .Add(a => a.Options, Countries)
            .Add(a => a.Classes, new AutocompleteClasses { Option = "py-2" }));

        Assert.Contains("form-select", rendered.Find("select").ClassList);
        Assert.Contains("form-control", rendered.Find("[role=combobox]").ClassList);
        Assert.Contains("dropdown-menu", rendered.Find("[data-e-popup]").ClassList);
        Assert.All(rendered.FindAll("[role=option]"), o => Assert.Equal(["dropdown-item", "rounded-1", "py-2"], o.ClassList));
    }

    private sealed record Product(string Sku, string Name);

    private static readonly Product[] Products = [new("A-1", "Anvil"), new("B-2", "Bellows")];

    [Fact]
    public void Complex_options_post_their_option_value_and_show_their_option_text()
    {
        var rendered = Render<EAutocomplete<Product>>(p => p
            .Add(a => a.Name, "product")
            .Add(a => a.Options, Products)
            .Add(a => a.OptionValue, product => product.Sku)
            .Add(a => a.OptionText, product => product.Name)
            .Add(a => a.Value, Products[1]));

        var options = rendered.FindAll("select option").Skip(1).ToList();
        Assert.Equal(["A-1", "B-2"], options.Select(o => o.GetAttribute("value")));
        Assert.Equal("Bellows", options.Single(o => o.HasAttribute("selected")).TextContent);
        Assert.Equal("B-2", rendered.Find("[data-e-value]").GetAttribute("value"));
        Assert.Equal("Bellows", rendered.Find("[data-e-combobox]").GetAttribute("value"));
    }

    [Fact]
    public void Complex_options_without_an_option_value_fail_with_what_to_set()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<EAutocomplete<Product>>(p => p
            .Add(a => a.Name, "product")
            .Add(a => a.Options, Products)));

        Assert.Contains("OptionValue", error.Message);
    }

    [Fact]
    public void A_server_search_over_complex_values_needs_a_way_to_find_them()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<EAutocomplete<Product>>(p => p
            .Add(a => a.Name, "product")
            .Add(a => a.OptionValue, product => product.Sku)
            .Add(a => a.OnSearch, _ => { })));

        Assert.Contains("FindValue", error.Message);
    }
}
