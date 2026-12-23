namespace Emblazor.BrowserTests;

/// <summary>An action that fails, on the server or on the way there, leaves the page saying what the server has.</summary>
[Collection(nameof(SampleServer))]
public sealed class ErrorRestoreTests(SampleServer server)
{
    private const string ServerFailure = "server";
    private const string NetworkFailure = "network";

    private async Task<IPage> OpenFailingAsync(string path, string failure)
    {
        var page = await server.OpenAsync(path);
        await page.RouteAsync($"**{path}", route => route.Request.Method != "POST" ? route.ContinueAsync()
            : failure == ServerFailure ? route.FulfillAsync(new() { Status = 500, Body = "Broken" })
            : route.AbortAsync());
        return page;
    }

    private static Task ToldAsync(IPage page, string failure) =>
        Assertions.Expect(page.Locator("[data-e-toast][data-level=error]"))
            .ToContainTextAsync(failure == ServerFailure ? "Something went wrong on the server." : "The server couldn't be reached.");

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_field_goes_back_to_the_saved_value(string failure)
    {
        var page = await OpenFailingAsync("/probe/inputs", failure);
        var select = page.Locator("select[name=department]");
        var saved = await select.InputValueAsync();

        await select.SelectOptionAsync(saved == "Design" ? "Support" : "Design");

        await ToldAsync(page, failure);
        await Assertions.Expect(select).ToHaveValueAsync(saved);
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_grid_cell_goes_back_to_the_saved_value(string failure)
    {
        var page = await OpenFailingAsync("/probe/grid", failure);
        var cell = page.Locator("[data-e-id='egrid-people'] tr[data-e-key='6'] td[data-e-col='Name']");
        var saved = await cell.InnerTextAsync();

        await cell.DblClickAsync();
        await cell.Locator("input").FillAsync("Someone Else");
        await cell.Locator("input").PressAsync("Enter");

        await ToldAsync(page, failure);
        await Assertions.Expect(cell).ToHaveTextAsync(saved);
        await Assertions.Expect(cell).ToHaveAttributeAsync("data-e-value", saved);
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_row_stays_when_its_action_fails(string failure)
    {
        var page = await OpenFailingAsync("/probe/grid", failure);
        var row = page.Locator("[data-e-id='egrid-people'] tr[data-e-key='9']");

        await row.Locator("[data-e-row-action='delete']").ClickAsync();
        await page.Locator("dialog[open] [data-e-slot='confirm']").ClickAsync();

        await ToldAsync(page, failure);
        await Assertions.Expect(row).ToHaveCountAsync(1);
        await Assertions.Expect(row).Not.ToHaveAttributeAsync("data-pending", "");
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_grid_selection_goes_back(string failure)
    {
        var page = await OpenFailingAsync("/probe/grid", failure);
        var row = page.Locator("[data-e-id='egrid-people'] tr[data-e-key='6']");

        await row.Locator("[data-e-select]").ClickAsync();

        await ToldAsync(page, failure);
        await Assertions.Expect(row.Locator("[data-e-select]")).Not.ToBeCheckedAsync();
        await Assertions.Expect(row).ToHaveAttributeAsync("aria-selected", "false");
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_tree_selection_goes_back(string failure)
    {
        var page = await OpenFailingAsync("/probe/tree", failure);
        var item = page.Locator("[data-e-id='etree-org'] li[data-e-key='dept:Design']");

        await item.Locator("[data-e-select]").First.ClickAsync();

        await ToldAsync(page, failure);
        await Assertions.Expect(item.Locator("[data-e-select]").First).Not.ToBeCheckedAsync();
        await Assertions.Expect(item).ToHaveAttributeAsync("aria-selected", "false");
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_form_keeps_what_was_typed_and_can_be_submitted_again(string failure)
    {
        var page = await OpenFailingAsync("/probe/form", failure);
        var name = page.Locator("input[name='Input.Name']");
        await name.FillAsync("Ada");
        await page.Locator("input[name='Input.Email']").FillAsync("ada@example.com");

        await page.GetByRole(AriaRole.Button, new() { Name = "Sign up" }).ClickAsync();

        await ToldAsync(page, failure);
        await Assertions.Expect(name).ToHaveValueAsync("Ada");
        await Assertions.Expect(page.Locator("form[data-e=form]")).Not.ToHaveAttributeAsync("data-pending", "");
        await page.UnrouteAllAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign up" }).ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast][data-level=success]")).ToContainTextAsync("Welcome, Ada!");
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task An_upload_is_marked_as_failed(string failure)
    {
        var page = await OpenFailingAsync("/probe/upload", failure);
        var field = page.Locator("[data-e=file-upload]:has(input[type=file][name='docs'])");

        await field.Locator("input[type=file]").SetInputFilesAsync(new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = "hello"u8.ToArray() });

        await ToldAsync(page, failure);
        await Assertions.Expect(field.Locator("[data-e-file]")).ToHaveAttributeAsync("data-state", "failed");
        await Assertions.Expect(field.Locator("progress")).ToBeHiddenAsync();
        await Assertions.Expect(field).Not.ToHaveAttributeAsync("data-pending", "");
    }

    [Theory, InlineData(ServerFailure), InlineData(NetworkFailure)]
    public async Task A_button_can_be_pressed_again(string failure)
    {
        var page = await OpenFailingAsync("/probe", failure);
        var button = page.GetByRole(AriaRole.Button, new() { Name = "Say hello" });

        await button.ClickAsync();

        await ToldAsync(page, failure);
        await Assertions.Expect(button).Not.ToHaveAttributeAsync("data-pending", "");
        await page.UnrouteAllAsync();
        await button.ClickAsync();
        await Assertions.Expect(page.Locator("[data-e-toast][data-level=success]")).ToContainTextAsync("Hello from the server");
    }
}
