using Microsoft.AspNetCore.Components;

namespace Emblazor.Tests.Fixtures.Analyzers;

public abstract class EditorBase : ComponentBase
{
    private AnalyzedPerson? _selected;

    protected int Page;

    protected void Select() => _selected = new();

    protected void Save() => Console.WriteLine(_selected!.Name + Page);
}
