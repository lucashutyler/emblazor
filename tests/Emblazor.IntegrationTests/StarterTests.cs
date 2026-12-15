extern alias Starter;

using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Starter::SampleProject.Data;

namespace Emblazor.IntegrationTests;

/// <summary>The starter app in SampleProject, with its data in a folder of its own for each test.</summary>
public sealed class StarterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("emblazor-starter-").FullName;
    private readonly StarterApp _app;

    public StarterTests() => _app = new(_folder);

    private Workspace Workspace => _app.Services.GetRequiredService<Workspace>();

    public void Dispose()
    {
        _app.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [InlineData("/", "Overview")]
    [InlineData("/projects", "Harbor Museum website")]
    [InlineData("/projects/1", "Map the ticket purchase")]
    [InlineData("/projects/1?project.tab=brief", "How will Harbor Museum know it worked?")]
    [InlineData("/tasks", "Alder &amp; Finch rebrand")]
    [InlineData("/tasks/2", "Include group bookings and member prices.")]
    [InlineData("/people", "jonas@northlight.example")]
    [InlineData("/settings", "Match the system")]
    public async Task Every_page_renders_its_content(string path, string content) =>
        Assert.Contains(content, await _app.Open().GetAsync(path));

    [Theory]
    [InlineData("/projects/99")]
    [InlineData("/tasks/99")]
    [InlineData("/nowhere")]
    public async Task What_does_not_exist_is_a_404_with_a_page(string path)
    {
        var response = await _app.Open().Client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("This page doesn't exist", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)));
    }

    [Fact]
    public async Task A_task_can_be_added_from_any_page()
    {
        var page = _app.Open();
        await page.GetAsync("/people");

        var result = await page.ActionAsync("eform-new-task-form", ("Input.Title", "Call the printer"), ("Input.ProjectId", "2"), ("Input.Priority", "High"));

        Assert.True(result.Ok, result.Body);
        var task = Assert.Single(Workspace.Tasks, t => t.Title == "Call the printer");
        Assert.Equal((2, Priority.High), (task.ProjectId, task.Priority));
    }

    [Fact]
    public async Task A_task_needs_a_project()
    {
        var page = _app.Open();
        await page.GetAsync("/");

        var result = await page.ActionAsync("eform-new-task-form", ("Input.Title", "Call the printer"), ("Input.ProjectId", ""));

        Assert.Equal(["Choose a project."], result.ErrorsFor("Input.ProjectId"));
    }

    [Fact]
    public async Task An_edited_cell_is_saved_and_still_there_after_a_restart()
    {
        var page = _app.Open();
        await page.GetAsync("/tasks");

        var result = await page.ActionAsync("egrid-tasks", ("e.action", "update"), ("e.key", "3"), ("v.Status", "Done"));

        Assert.True(result.Ok, result.Body);
        using var restarted = new StarterApp(_folder);
        Assert.Equal(WorkStatus.Done, restarted.Services.GetRequiredService<Workspace>().FindTask(3)!.Status);
    }

    [Fact]
    public async Task A_task_page_saves_its_form()
    {
        var page = _app.Open();
        await page.GetAsync("/tasks/2");

        var result = await page.ActionAsync("eform-task-form", ("Item.Title", "Map ticket sales"), ("Item.Status", "Done"), ("Item.Priority", "Low"), ("Item.PersonId", "3"));

        Assert.True(result.Ok, result.Body);
        var task = Workspace.FindTask(2)!;
        Assert.Equal(("Map ticket sales", WorkStatus.Done, 3, 1), (task.Title, task.Status, task.PersonId, task.ProjectId));
    }

    [Fact]
    public async Task Two_people_cannot_share_an_address()
    {
        var page = _app.Open();
        await page.GetAsync("/people");

        var result = await page.ActionAsync("egrid-people", ("e.action", "update"), ("e.key", "1"), ("v.Email", "mei@northlight.example"));

        Assert.Equal(["Someone already uses that address."], result.ErrorsFor("Email"));
        Assert.Equal("amara@northlight.example", Workspace.FindPerson(1)!.Email);
    }

    [Fact]
    public async Task Removing_a_person_leaves_their_tasks_with_nobody()
    {
        var page = _app.Open();
        await page.GetAsync("/people");

        var result = await page.ActionAsync("egrid-people", ("e.action", "row"), ("e.key", "2"), ("e.name", "remove"));

        Assert.True(result.Ok, result.Body);
        Assert.Null(Workspace.FindPerson(2));
        Assert.Null(Workspace.FindTask(2)!.PersonId);
    }

    [Fact]
    public void Deleting_a_project_deletes_its_tasks_and_documents()
    {
        Workspace.UpdateDocument(Workspace.BriefOf(1), () => [1], _ => [2]);

        Assert.True(Workspace.DeleteProject(1));

        Assert.DoesNotContain(Workspace.Tasks, t => t.ProjectId == 1);
        Assert.Equal([1], Workspace.ReadDocument(Workspace.BriefOf(1), () => [1]));
    }

    private sealed class StarterApp(string folder) : WebApplicationFactory<Workspace>
    {
        public PageSession Open() => new(CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true }));

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("Workspace:Folder", folder);
    }
}
