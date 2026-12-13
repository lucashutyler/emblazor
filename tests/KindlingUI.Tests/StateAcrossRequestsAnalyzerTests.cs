using System.Collections.Immutable;
using KindlingUI.Analyzers;
using Microsoft.AspNetCore.Components;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace KindlingUI.Tests;

/// <summary>Components are written the way the Razor compiler generates them, since that's what the analyzer sees.</summary>
public sealed class StateAcrossRequestsAnalyzerTests
{
    private const string Usings = """
        using System.Threading.Tasks;
        using KindlingUI;
        using Microsoft.AspNetCore.Components;
        using Microsoft.AspNetCore.Components.Rendering;
        public sealed class Person { public int Id { get; set; } public string Name { get; set; } = ""; }
        """;

    [Fact]
    public async Task A_field_set_in_another_handler_and_read_in_a_grid_handler_is_reported()
    {
        var diagnostics = await AnalyzeAsync("""
            public class People : ComponentBase
            {
                private Person? _selected;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.OpenComponent<KGrid<Person>>(0);
                    builder.AddComponentParameter(1, nameof(KGrid<Person>.OnRowUpdated), EventCallback.Factory.Create<RowUpdate<Person>>(this, Save));
                    builder.CloseComponent();
                    builder.OpenComponent<KButton>(2);
                    builder.AddComponentParameter(3, nameof(KButton.OnClick), EventCallback.Factory.Create(this, () => Select(new Person())));
                    builder.CloseComponent();
                }

                private void Select(Person person) => _selected = person;

                private void Save(RowUpdate<Person> update) => update.ApplyTo(_selected!);
            }
            """);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("KUI0001", diagnostic.Id);
        Assert.Contains("'_selected' is read in the event handler 'Save' but set in 'Select'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task A_counter_incremented_by_a_button_handler_is_reported()
    {
        var diagnostics = await AnalyzeAsync("""
            public class Counter : ComponentBase
            {
                private int Clicks { get; set; }

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.OpenComponent<KButton>(0);
                    builder.AddComponentParameter(1, nameof(KButton.OnClick), EventCallback.Factory.Create(this, Click));
                    builder.CloseComponent();
                }

                private void Click() => Clicks++;
            }
            """);

        Assert.Contains("an earlier request to 'Click'", Assert.Single(diagnostics).GetMessage());
    }

    [Fact]
    public async Task State_rebuilt_on_every_request_is_not_reported()
    {
        var diagnostics = await AnalyzeAsync("""
            public class Settings : ComponentBase
            {
                private readonly Person _defaults = new();
                private Person _input = new();
                private Person? _loaded;
                private string _status = "";

                [Parameter] public int Id { get; set; }

                [SupplyParameterFromQuery] public string? Tab { get; set; }

                protected override void OnInitialized() => Load();

                private void Load() => _loaded = new Person { Id = Id };

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.OpenComponent<KForm>(0);
                    builder.AddComponentParameter(1, nameof(KForm.OnValidSubmit), EventCallback.Factory.Create<FormSubmission>(this, SaveAsync));
                    builder.CloseComponent();
                }

                private Task SaveAsync(FormSubmission submission)
                {
                    _status = "saving";
                    var name = _input.Name + _defaults.Name + _loaded!.Name + Tab + Id + _status;
                    return Task.CompletedTask;
                }
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Handlers_wired_to_other_components_are_not_checked()
    {
        var diagnostics = await AnalyzeAsync("""
            public class Plain : ComponentBase
            {
                private int _count;

                protected override void BuildRenderTree(RenderTreeBuilder builder)
                {
                    builder.OpenElement(0, "button");
                    builder.AddAttribute(1, "onclick", EventCallback.Factory.Create(this, Increment));
                    builder.CloseElement();
                }

                private void Increment() => _count++;
            }
            """);

        Assert.Empty(diagnostics);
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string component)
    {
        var compilation = CSharpCompilation.Create(
            "Consumer",
            [CSharpSyntaxTree.ParseText(Usings + "\n" + component, cancellationToken: Xunit.TestContext.Current.CancellationToken)],
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics(Xunit.TestContext.Current.CancellationToken).Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));

        return await compilation.WithAnalyzers([new StateAcrossRequestsAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(Xunit.TestContext.Current.CancellationToken);
    }

    private static IEnumerable<MetadataReference> References()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return platform
            .Concat([typeof(ComponentBase).Assembly.Location, typeof(KButton).Assembly.Location])
            .Distinct()
            .Select(path => MetadataReference.CreateFromFile(path));
    }
}
