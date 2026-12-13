namespace KindlingUI;

/// <summary>
/// Files uploaded by a standalone <see cref="KFileUpload{TValue}"/> through its OnUpload callback, already
/// checked against its Accept, MaxFileSize and MaxFiles. Call <see cref="Reject"/> to refuse them; the field
/// shows the message.
/// </summary>
public sealed record FileUpload
{
    private readonly List<string> _errors = [];

    internal FileUpload(string name, IReadOnlyList<IFormFile> files)
    {
        Name = name;
        Files = files;
    }

    /// <summary>The field's name, from its <c>Name</c> parameter or bound expression.</summary>
    public string Name { get; }

    /// <summary>The uploaded files. Read or copy them before the handler returns; they're gone after the request.</summary>
    public IReadOnlyList<IFormFile> Files { get; }

    public bool IsRejected => _errors.Count > 0;

    internal IReadOnlyList<string> Errors => _errors;

    public void Reject(string message) => _errors.Add(message);
}
