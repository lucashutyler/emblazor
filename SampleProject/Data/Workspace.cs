using System.Text.Json;

namespace SampleProject.Data;

/// <summary>
/// Everything the app stores, in one folder: a JSON file for the records and a file for each document. It stands in
/// for a database, so it hands out copies and saves one change at a time. Replace it with your own data access.
/// </summary>
public sealed class Workspace
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private readonly Lock _lock = new();
    private readonly string _folder;
    private readonly string _file;
    private Records _records;

    public Workspace(IConfiguration configuration, IHostEnvironment environment)
    {
        _folder = Path.Combine(environment.ContentRootPath, configuration["Workspace:Folder"] ?? "App_Data");
        _file = Path.Combine(_folder, "workspace.json");
        Directory.CreateDirectory(_folder);
        _records = File.Exists(_file) ? JsonSerializer.Deserialize<Records>(File.ReadAllBytes(_file), Json)! : SampleData.Create();
    }

    public Settings Settings => Read(r => r.Settings with { });

    public IReadOnlyList<Project> Projects => Read(r => r.Projects.Select(p => p with { }).OrderBy(p => p.Name).ToList());

    public IReadOnlyList<WorkItem> Tasks => Read(r => r.Tasks.Select(t => t with { }).ToList());

    public IReadOnlyList<Person> People => Read(r => r.People.Select(p => p with { }).OrderBy(p => p.Name).ToList());

    public Project? FindProject(int id) => Projects.FirstOrDefault(p => p.Id == id);

    public WorkItem? FindTask(int id) => Tasks.FirstOrDefault(t => t.Id == id);

    public Person? FindPerson(int? id) => People.FirstOrDefault(p => p.Id == id);

    public void Save(Settings settings) => Change(r => r.Settings = settings with { });

    public Project Save(Project project) => Change(r => Put(r, r.Projects, project with { }, p => p.Id, (p, id) => p.Id = id));

    public WorkItem Save(WorkItem task) => Change(r => Put(r, r.Tasks, task with { }, t => t.Id, (t, id) => t.Id = id));

    public Person Save(Person person) => Change(r => Put(r, r.People, person with { }, p => p.Id, (p, id) => p.Id = id));

    public bool DeleteTask(int id) => Change(r => r.Tasks.RemoveAll(t => t.Id == id) > 0);

    public bool DeletePerson(int id) => Change(r =>
    {
        r.Tasks.Where(t => t.PersonId == id).ToList().ForEach(t => t.PersonId = null);
        return r.People.RemoveAll(p => p.Id == id) > 0;
    });

    public bool DeleteProject(int id) => Change(r =>
    {
        r.Tasks.RemoveAll(t => t.ProjectId == id);
        File.Delete(PathOf(BriefOf(id)));
        File.Delete(PathOf(BudgetOf(id)));
        return r.Projects.RemoveAll(p => p.Id == id) > 0;
    });

    public void Reset()
    {
        lock (_lock)
        {
            foreach (var document in Directory.EnumerateFiles(_folder, "*.doc.json"))
            {
                File.Delete(document);
            }

            File.Delete(_file);
            _records = SampleData.Create();
        }
    }

    public static string BriefOf(int projectId) => $"brief-{projectId}";

    public static string BudgetOf(int projectId) => $"budget-{projectId}";

    /// <summary>A document's content, or what <paramref name="create"/> returns when nobody has edited it yet.</summary>
    public byte[] ReadDocument(string name, Func<byte[]> create)
    {
        lock (_lock)
        {
            return File.Exists(PathOf(name)) ? File.ReadAllBytes(PathOf(name)) : create();
        }
    }

    /// <summary>Reads, changes and writes a document as one step. <paramref name="change"/> returns null to leave it.</summary>
    public void UpdateDocument(string name, Func<byte[]> create, Func<byte[], byte[]?> change)
    {
        lock (_lock)
        {
            if (change(ReadDocument(name, create)) is { } content)
            {
                Write(PathOf(name), content);
            }
        }
    }

    private string PathOf(string document) => Path.Combine(_folder, $"{document}.doc.json");

    private T Read<T>(Func<Records, T> read)
    {
        lock (_lock)
        {
            return read(_records);
        }
    }

    private T Change<T>(Func<Records, T> change)
    {
        lock (_lock)
        {
            var result = change(_records);
            Write(_file, JsonSerializer.SerializeToUtf8Bytes(_records, Json));
            return result;
        }
    }

    // Written beside the file and moved over it, so a crash halfway leaves the old version.
    private static void Write(string path, byte[] content)
    {
        File.WriteAllBytes(path + ".new", content);
        File.Move(path + ".new", path, overwrite: true);
    }

    private static T Put<T>(Records records, List<T> list, T item, Func<T, int> id, Action<T, int> setId)
    {
        if (id(item) == 0)
        {
            setId(item, ++records.LastId);
            list.Add(item);
            return item;
        }

        var index = list.FindIndex(each => id(each) == id(item));
        if (index >= 0)
        {
            list[index] = item;
        }

        return item;
    }

    internal sealed class Records
    {
        public int LastId { get; set; }
        public Settings Settings { get; set; } = new();
        public List<Project> Projects { get; set; } = [];
        public List<WorkItem> Tasks { get; set; } = [];
        public List<Person> People { get; set; } = [];
    }
}
