using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace KindlingUI.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class FileUploadActionTests(SampleApp app)
{
    private const string Path = "/probe/upload";
    private const string Upload = "kfileupload-docs";
    private const string Form = "kform-apply";

    private sealed record UploadFile(string Name, string FileName, string ContentType, byte[] Content)
    {
        public static UploadFile Text(string name, string fileName, string text) => new(name, fileName, "text/plain", Encoding.UTF8.GetBytes(text));

        public static UploadFile Sized(string name, string fileName, int bytes, string contentType = "text/plain") => new(name, fileName, contentType, new byte[bytes]);
    }

    private async Task<PageSession> OpenAsync()
    {
        var session = app.Open();
        await session.GetAsync(Path);
        return session;
    }

    private static async Task<HttpResponseMessage> PostFilesAsync(PageSession session, string formName, bool action, (string Name, string Value)[] fields, params UploadFile[] files)
    {
        var content = new MultipartFormDataContent
        {
            { new StringContent(formName), "_handler" },
            { new StringContent(session.TokenFor(formName)), "__RequestVerificationToken" },
        };
        foreach (var (name, value) in fields)
        {
            content.Add(new StringContent(value), name);
        }

        foreach (var file in files)
        {
            var part = new ByteArrayContent(file.Content);
            part.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(part, file.Name, file.FileName);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Path) { Content = content };
        if (action)
        {
            request.Headers.Add("Kindling-Action", "1");
        }

        return await session.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<ActionResult> ActionAsync(PageSession session, string formName, (string Name, string Value)[] fields, params UploadFile[] files)
    {
        var response = await PostFilesAsync(session, formName, action: true, fields, files);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new ActionResult(response.StatusCode, JsonDocument.Parse(body).RootElement, body);
    }

    [Fact]
    public async Task A_standalone_upload_hands_the_files_to_OnUpload()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Upload, [], UploadFile.Text("docs", "a.txt", "hello"), UploadFile.Text("docs", "b.txt", "hello world"));

        Assert.True(result.Ok);
        Assert.Contains("Received a.txt (5 bytes), b.txt (11 bytes).", result.Body);
    }

    [Fact]
    public async Task An_oversized_upload_is_rejected_on_the_server()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Upload, [], UploadFile.Sized("docs", "big.txt", 5000));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["big.txt is larger than 4 KB."], result.ErrorsFor("docs"));
        Assert.DoesNotContain("Received", result.Body);
    }

    [Fact]
    public async Task A_file_type_outside_Accept_is_rejected_on_the_server()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Upload, [], UploadFile.Sized("docs", "photo.png", 10, "image/png"));

        Assert.Equal(["photo.png isn't an accepted file type."], result.ErrorsFor("docs"));
    }

    [Fact]
    public async Task More_files_than_MaxFiles_are_rejected_on_the_server()
    {
        var session = await OpenAsync();

        var files = Enumerable.Range(1, 4).Select(i => UploadFile.Text("docs", $"{i}.txt", "x")).ToArray();
        var result = await ActionAsync(session, Upload, [], files);

        Assert.Equal(["Too many files. The limit is 3."], result.ErrorsFor("docs"));
    }

    [Fact]
    public async Task An_upload_without_files_is_rejected()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Upload, [("docs", "")]);

        Assert.Equal(["Required"], result.ErrorsFor("docs"));
    }

    [Fact]
    public async Task OnUpload_can_refuse_the_files()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Upload, [], UploadFile.Text("docs", "refuse-me.txt", "no"));

        Assert.Equal(["That file was refused."], result.ErrorsFor("docs"));
    }

    [Fact]
    public async Task An_upload_without_the_antiforgery_token_is_rejected()
    {
        var session = await OpenAsync();

        var response = await session.PostAsync(Upload, [], action: true, includeToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Without_javascript_a_successful_upload_redirects_back_with_its_toast()
    {
        var session = await OpenAsync();

        var response = await PostFilesAsync(session, Upload, action: false, [], UploadFile.Text("docs", "plain.txt", "hi"));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Contains("Received plain.txt (2 bytes).", await session.GetAsync(Path));
    }

    [Fact]
    public async Task Without_javascript_a_rejected_upload_renders_the_error_on_the_page()
    {
        var session = await OpenAsync();

        var response = await PostFilesAsync(session, Upload, action: false, [], UploadFile.Sized("docs", "big.txt", 5000));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("big.txt is larger than 4 KB.", html);
    }

    [Fact]
    public async Task In_a_form_posted_files_bind_to_the_model()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Form, [("Input.Name", "Ada")],
            UploadFile.Text("Input.Resume", "cv.txt", "hello world"),
            UploadFile.Text("Input.Attachments", "a.txt", "a"),
            UploadFile.Text("Input.Attachments", "b.txt", "b"));

        Assert.True(result.Ok);
        Assert.Contains("Applied as Ada with cv.txt (11 bytes) and 2 attachments.", result.Body);
    }

    [Fact]
    public async Task In_a_form_a_missing_required_file_is_a_field_error()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Form, [("Input.Name", "Ada"), ("Input.Resume", "")]);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["The Resume field is required."], result.ErrorsFor("Input.Resume"));
    }

    [Fact]
    public async Task In_a_form_files_that_break_the_limits_are_field_errors()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Form, [("Input.Name", "Ada")],
            UploadFile.Sized("Input.Resume", "cv.txt", 2000),
            UploadFile.Text("Input.Attachments", "a.txt", "a"),
            UploadFile.Text("Input.Attachments", "b.txt", "b"),
            UploadFile.Text("Input.Attachments", "c.txt", "c"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Status);
        Assert.Equal(["cv.txt is larger than 1 KB."], result.ErrorsFor("Input.Resume"));
        Assert.Equal(["Too many files. The limit is 2."], result.ErrorsFor("Input.Attachments"));
    }

    [Fact]
    public async Task In_a_form_a_second_file_for_a_single_file_field_is_rejected()
    {
        var session = await OpenAsync();

        var result = await ActionAsync(session, Form, [("Input.Name", "Ada")],
            UploadFile.Text("Input.Resume", "one.txt", "1"),
            UploadFile.Text("Input.Resume", "two.txt", "2"));

        Assert.Equal(["Too many files. The limit is 1."], result.ErrorsFor("Input.Resume"));
    }
}
