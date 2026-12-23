namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class LocalizationTests(SampleServer server)
{
    private const string Grid = "[data-e-id='egrid-people']";

    [Fact]
    public async Task Invalid_input_is_explained_with_the_apps_strings_not_the_browsers()
    {
        var page = await server.OpenAsync("/probe/inputs");
        var seats = page.GetByLabel("Seats");

        await seats.FillAsync("99");
        await page.Locator("form[data-e='form'] button[type=submit]", new() { HasText = "Save" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-error-for='Input.Seats']")).ToHaveTextAsync("Enter 50 or less.");
    }

    [Fact]
    public async Task Loaded_rows_sort_in_the_documents_language()
    {
        var page = await server.OpenAsync("/probe/grid");
        await page.EvaluateAsync("""
            grid => {
                document.documentElement.lang = 'sv';
                const cells = [...document.querySelectorAll(`${grid} tbody tr[data-e-key] td[data-e-col='Name']`)];
                cells.forEach((cell, index) => cell.dataset.eSort = cell.dataset.eText = index === 0 ? 'ö' : index === 1 ? 'z' : 'a');
            }
            """, Grid);

        await page.Locator($"{Grid} th[data-e-col='Name'] a").ClickAsync();

        var sorted = await page.Locator($"{Grid} tbody tr[data-e-key] td[data-e-col='Name']").EvaluateAllAsync<string[]>("cells => cells.map(c => c.dataset.eSort)");
        Assert.Equal(["ö", "z"], sorted.Take(2));
    }
}
