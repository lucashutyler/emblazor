namespace KindlingUI;

/// <summary>
/// A value saved from a standalone field (one outside a <see cref="KForm"/>) through its OnChange
/// callback. Call <see cref="Reject"/> to refuse it; the field shows the message and keeps the user's input.
/// </summary>
public sealed record ValueChange<TValue>
{
    private readonly List<string> _errors = [];

    internal ValueChange(string name, TValue? value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>The field's name, from its <c>Name</c> parameter or bound expression.</summary>
    public string Name { get; }

    public TValue? Value { get; }

    public bool IsRejected => _errors.Count > 0;

    internal IReadOnlyList<string> Errors => _errors;

    public void Reject(string message) => _errors.Add(message);
}
