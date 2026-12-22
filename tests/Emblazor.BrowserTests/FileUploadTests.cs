using System.Text;

namespace Emblazor.BrowserTests;

[Collection(nameof(SampleServer))]
public sealed class FileUploadTests(SampleServer server)
{
    private const string Path = "/probe/upload";

    private static ILocator Field(IPage page, string name) => page.Locator($"[data-e=file-upload]:has(input[type=file][name='{name}'])");

    private static ILocator Input(IPage page, string name) => Field(page, name).Locator("input[type=file]");

    private static FilePayload Text(string name, string content) => new() { Name = name, MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes(content) };

    private static FilePayload Sized(string name, int bytes, string mimeType = "text/plain") => new() { Name = name, MimeType = mimeType, Buffer = new byte[bytes] };

    [Fact]
    public async Task A_standalone_upload_shows_its_progress_and_then_the_result()
    {
        var page = await server.OpenAsync(Path);
        var field = Field(page, "docs");
        var progress = field.Locator("progress");

        var answer = await page.HoldPostsAsync($"**{Path}");

        await Input(page, "docs").SetInputFilesAsync([Text("notes.txt", "hello world"), Text("todo.txt", "ship it")]);

        await Assertions.Expect(field).ToHaveAttributeAsync("data-state", "uploading");
        await Assertions.Expect(progress).ToBeVisibleAsync();
        answer.SetResult();
        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Received notes.txt (11 bytes), todo.txt (7 bytes).");
        await Assertions.Expect(progress).ToBeHiddenAsync();
        Assert.Equal(1, await progress.EvaluateAsync<double>("p => p.value"));
        await Assertions.Expect(field.Locator("[data-e-file]")).ToHaveCountAsync(2);
        await Assertions.Expect(field.Locator("[data-e-file]").First).ToHaveAttributeAsync("data-state", "uploaded");
        await Assertions.Expect(field.Locator("[data-e-file]").First).ToContainTextAsync("notes.txt");
        await Assertions.Expect(field.Locator("[data-e-file]").First).ToContainTextAsync("11 B");
        Assert.Equal(0, await Input(page, "docs").EvaluateAsync<int>("input => input.files.length"));
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_file_over_the_size_limit_is_refused_in_the_browser_without_a_request()
    {
        var page = await server.OpenAsync(Path);
        var posts = 0;
        page.Request += (_, request) => posts += request.Method == "POST" ? 1 : 0;

        await Input(page, "docs").SetInputFilesAsync(Sized("huge.txt", 5000));

        await Assertions.Expect(Field(page, "docs").Locator("[data-e-error-for]")).ToHaveTextAsync("huge.txt is larger than 4 KB.");
        await Assertions.Expect(Input(page, "docs")).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.Equal(0, posts);
    }

    [Fact]
    public async Task A_refused_upload_shows_the_server_message_on_the_field()
    {
        var page = await server.OpenAsync(Path);

        await Input(page, "docs").SetInputFilesAsync(Text("refuse.txt", "no"));

        await Assertions.Expect(Field(page, "docs").Locator("[data-e-error-for]")).ToHaveTextAsync("That file was refused.");
        await Assertions.Expect(Field(page, "docs").Locator("[data-e-file]")).ToHaveAttributeAsync("data-state", "failed");
    }

    [Fact]
    public async Task Files_chosen_in_a_form_are_listed_with_sizes_and_can_be_removed()
    {
        var page = await server.OpenAsync(Path);
        var field = Field(page, "Input.Attachments");
        var items = field.Locator("[data-e-file]");

        await Input(page, "Input.Attachments").SetInputFilesAsync([Text("a.txt", "a"), Text("b.txt", "bb")]);
        await Assertions.Expect(items).ToHaveCountAsync(2);
        await Assertions.Expect(items.Nth(1)).ToContainTextAsync("b.txt");
        await Assertions.Expect(items.Nth(1)).ToContainTextAsync("2 B");

        await field.GetByRole(AriaRole.Button, new() { Name = "Remove a.txt" }).ClickAsync();
        await Assertions.Expect(items).ToHaveCountAsync(1);
        Assert.Equal(["b.txt"], await Input(page, "Input.Attachments").EvaluateAsync<string[]>("input => [...input.files].map(f => f.name)"));

        await Input(page, "Input.Attachments").SetInputFilesAsync([Text("c.txt", "c"), Text("d.txt", "d")]);
        await Assertions.Expect(items).ToHaveCountAsync(2);
        await Assertions.Expect(field.Locator("[data-e-error-for]")).ToHaveTextAsync("Too many files. The limit is 2.");
        Assert.Equal(["b.txt", "c.txt"], await Input(page, "Input.Attachments").EvaluateAsync<string[]>("input => [...input.files].map(f => f.name)"));
    }

    [Fact]
    public async Task A_file_type_outside_Accept_is_refused_in_the_browser()
    {
        var page = await server.OpenAsync(Path);

        await Input(page, "Input.Resume").SetInputFilesAsync(Sized("photo.png", 10, "image/png"));

        await Assertions.Expect(Field(page, "Input.Resume").Locator("[data-e-error-for]")).ToHaveTextAsync("photo.png isn't an accepted file type.");
        Assert.Equal(0, await Input(page, "Input.Resume").EvaluateAsync<int>("input => input.files.length"));
    }

    [Fact]
    public async Task Submitting_the_form_posts_the_chosen_files()
    {
        var page = await server.OpenAsync(Path);

        await page.Locator("input[name='Input.Name']").FillAsync("Ada");
        await Input(page, "Input.Resume").SetInputFilesAsync(Text("cv.txt", "hello world"));
        await Input(page, "Input.Attachments").SetInputFilesAsync(Text("cover.txt", "hi"));
        await page.GetByRole(AriaRole.Button, new() { Name = "Apply" }).ClickAsync();

        await Assertions.Expect(page.Locator("[data-e-toast]")).ToContainTextAsync("Applied as Ada with cv.txt (11 bytes) and 1 attachments.");
        Assert.Empty(server.ErrorsOn(page));
    }

    [Fact]
    public async Task A_missing_required_file_is_flagged_before_posting()
    {
        var page = await server.OpenAsync(Path);

        await page.Locator("input[name='Input.Name']").FillAsync("Ada");
        await page.GetByRole(AriaRole.Button, new() { Name = "Apply" }).ClickAsync();

        await Assertions.Expect(Input(page, "Input.Resume")).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Field(page, "Input.Resume").Locator("[data-e-error-for]")).ToBeVisibleAsync();

        await Input(page, "Input.Resume").SetInputFilesAsync(Text("cv.txt", "hello"));
        await Assertions.Expect(Field(page, "Input.Resume").Locator("[data-e-error-for]")).ToBeHiddenAsync();
    }
}
