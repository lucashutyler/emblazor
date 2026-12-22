using System.Text.RegularExpressions;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed partial class AutocompleteTests(SampleServer server)
{
    private const string Path = "/probe/autocomplete";

    private static ILocator Field(IPage page, string name) => page.Locator($"[data-e=autocomplete]:has([data-e-value][name='{name}'])");

    private static ILocator Combobox(IPage page, string name) => Field(page, name).Locator("[role=combobox]");

    private static ILocator Value(IPage page, string name) => Field(page, name).Locator("[data-e-value]");

    private static ILocator ActiveOption(IPage page, string name) => Field(page, name).Locator("[role=option][aria-selected=true]");

    [Fact]
    public async Task The_keyboard_moves_through_a_static_list_and_Enter_picks_an_option()
    {
        var page = await server.OpenAsync(Path);
        var combobox = page.GetByRole(AriaRole.Combobox, new() { Name = "Department" });

        await combobox.FillAsync("");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "true");
        await combobox.PressAsync("ArrowDown");
        await Assertions.Expect(ActiveOption(page, "Input.Department")).ToHaveTextAsync("Engineering");
        await combobox.PressAsync("ArrowDown");
        await Assertions.Expect(ActiveOption(page, "Input.Department")).ToHaveTextAsync("Design");
        await combobox.PressAsync("End");
        await Assertions.Expect(ActiveOption(page, "Input.Department")).ToHaveTextAsync("People Ops");
        await combobox.PressAsync("Home");
        await Assertions.Expect(ActiveOption(page, "Input.Department")).ToHaveTextAsync("Engineering");
        await combobox.PressAsync("ArrowUp");
        var active = ActiveOption(page, "Input.Department");
        await Assertions.Expect(active).ToHaveTextAsync("People Ops");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-activedescendant", (await active.GetAttributeAsync("id"))!);
        await combobox.PressAsync("Enter");

        await Assertions.Expect(combobox).ToHaveValueAsync("People Ops");
        await Assertions.Expect(Value(page, "Input.Department")).ToHaveValueAsync("PeopleOps");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task Typing_filters_a_static_list_in_the_browser_without_requests()
    {
        var page = await server.OpenAsync(Path);
        var actions = 0;
        page.Request += (_, request) => actions += request.Method == "POST" ? 1 : 0;
        var combobox = Combobox(page, "Input.Department");

        await combobox.FillAsync("sup");
        await Assertions.Expect(Field(page, "Input.Department").Locator("[role=option]:visible")).ToHaveTextAsync(["Support"]);
        await combobox.FillAsync("zzz");
        await Assertions.Expect(Field(page, "Input.Department").Locator("[data-e-status]")).ToHaveTextAsync("No matches");

        Assert.Equal(0, actions);
    }

    [Fact]
    public async Task Escape_closes_the_list_and_leaving_unmatched_text_restores_the_last_choice()
    {
        var page = await server.OpenAsync(Path);
        var combobox = Combobox(page, "Input.Department");

        await combobox.FillAsync("Marketing");
        await combobox.PressAsync("Escape");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-expanded", "false");
        await combobox.PressAsync("Tab");

        await Assertions.Expect(combobox).ToHaveValueAsync("Engineering");
        await Assertions.Expect(Value(page, "Input.Department")).ToHaveValueAsync("Engineering");
    }

    [Fact]
    public async Task AllowCustomValue_keeps_text_that_matches_no_option()
    {
        var page = await server.OpenAsync(Path);
        var combobox = Combobox(page, "Input.City");

        await combobox.FillAsync("Reykjavík");
        await combobox.PressAsync("Tab");

        await Assertions.Expect(Value(page, "Input.City")).ToHaveValueAsync("Reykjavík");
    }

    [Fact]
    public async Task A_server_search_waits_for_a_pause_in_typing_and_sends_one_request()
    {
        var page = await server.OpenPausedAsync(Path);
        var searches = new List<string>();
        page.Request += (_, request) =>
        {
            if (request.Method == "POST" && request.PostData?.Contains("eautocomplete-search-Input-PersonId") == true)
            {
                searches.Add(request.PostData);
            }
        };
        var combobox = Combobox(page, "Input.PersonId");

        foreach (var letter in "ada")
        {
            await page.Clock.RunForAsync(200);
            await combobox.PressSequentiallyAsync($"{letter}");
        }

        await page.Clock.RunForAsync(200);
        Assert.Empty(searches);
        await page.Clock.RunForAsync(100);
        await page.Clock.ResumeAsync();
        var options = Field(page, "Input.PersonId").Locator("[role=option]");
        await Assertions.Expect(options.First).ToBeVisibleAsync();

        Assert.Single(searches);
        Assert.All(await options.AllTextContentsAsync(), text => Assert.Contains("ada", text, StringComparison.OrdinalIgnoreCase));
        var first = await options.First.TextContentAsync();
        await combobox.PressAsync("ArrowDown");
        await combobox.PressAsync("Enter");
        await Assertions.Expect(combobox).ToHaveValueAsync(first!);
        await Assertions.Expect(Value(page, "Input.PersonId")).ToHaveValueAsync(DigitsOnly());
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_failing_search_is_reported_in_the_list_and_the_field_keeps_working()
    {
        var page = await server.OpenAsync(Path);
        var combobox = Combobox(page, "broken");
        var status = Field(page, "broken").Locator("[data-e-status]");

        await combobox.PressSequentiallyAsync("ada");
        await Assertions.Expect(status).ToHaveTextAsync("The search couldn't be completed.");
        await combobox.PressSequentiallyAsync("m");
        await Assertions.Expect(status).ToHaveTextAsync("The search couldn't be completed.");

        await Assertions.Expect(combobox).ToBeEditableAsync();
        await Assertions.Expect(combobox).ToHaveValueAsync("adam");
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Submitting_the_form_posts_the_chosen_values()
    {
        var page = await server.OpenAsync(Path);
        var person = Combobox(page, "Input.PersonId");

        await person.PressSequentiallyAsync("grace");
        await Assertions.Expect(Field(page, "Input.PersonId").Locator("[role=option]").First).ToBeVisibleAsync();
        await person.PressAsync("ArrowDown");
        await person.PressAsync("Enter");
        var name = await person.InputValueAsync();
        await Combobox(page, "Input.Department").FillAsync("sal");
        await Combobox(page, "Input.Department").PressAsync("ArrowDown");
        await Combobox(page, "Input.Department").PressAsync("Enter");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync($"Saved {name} in Sales, no city.");
    }

    [Fact]
    public async Task A_required_choice_left_empty_is_flagged_on_the_combobox()
    {
        var page = await server.OpenAsync(Path);

        await page.GetByRole(AriaRole.Button, new() { Name = "Save" }).ClickAsync();

        await Assertions.Expect(Combobox(page, "Input.PersonId")).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Field(page, "Input.PersonId").Locator("[data-e-error-for]")).ToBeVisibleAsync();
        await Assertions.Expect(Combobox(page, "Input.PersonId")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Clicking_an_option_in_a_standalone_field_saves_it_through_OnChange()
    {
        var page = await server.OpenAsync(Path);
        var combobox = Combobox(page, "team");

        await combobox.ClickAsync();
        await Field(page, "team").Locator("[role=option]", new() { HasText = "Design" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Team set to Design.");

        await combobox.ClickAsync();
        await Field(page, "team").Locator("[role=option]", new() { HasText = "People Ops" }).ClickAsync();
        await Assertions.Expect(Field(page, "team").Locator("[data-e-error-for]")).ToHaveTextAsync("People Ops is full.");
        await Assertions.Expect(combobox).ToHaveAttributeAsync("aria-invalid", "true");
    }

    [GeneratedRegex(@"^\d+$")]
    private static partial Regex DigitsOnly();
}
