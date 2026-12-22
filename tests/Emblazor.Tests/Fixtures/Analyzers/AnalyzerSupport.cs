namespace Emblazor.Tests.Fixtures.Analyzers;

/// <summary>Shared by the analyzer fixtures, which are compiled by Razor and then analyzed from its output.</summary>
public sealed class AnalyzedPerson
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
}

public sealed class AnalyzedPeople
{
    public AnalyzedPerson? Find(object key) => new() { Id = (int)key };

    public void Save()
    {
    }
}
