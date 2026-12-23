using System.Collections.Immutable;
using Emblazor.Analyzers;
using Emblazor.Tests.Fixtures.Analyzers;
using Microsoft.AspNetCore.Components;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Emblazor.Tests;

/// <summary>The analyzers run on what the Razor compiler generated for the components in Fixtures/Analyzers.</summary>
public sealed class AnalyzerTests
{
    [Theory]
    [InlineData(typeof(StateAcrossRequestsAnalyzer))]
    [InlineData(typeof(RenderModeAnalyzer))]
    public void Each_rules_help_link_is_its_own_page_in_the_repository(Type analyzer)
    {
        var rule = Assert.Single(((DiagnosticAnalyzer)Activator.CreateInstance(analyzer)!).SupportedDiagnostics);
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Emblazor.slnx")))
        {
            folder = folder.Parent!;
        }

        Assert.EndsWith($"/blob/main/docs/analyzers/{rule.Id}.md", rule.HelpLinkUri);
        Assert.Contains(rule.Id, File.ReadAllText(Path.Combine(folder.FullName, "docs", "analyzers", $"{rule.Id}.md")));
    }

    [Fact]
    public async Task The_readme_handler_that_reads_an_earlier_requests_state_is_reported_at_its_razor_line()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("ReadmeStaleState"));

        Assert.Equal("EMB0001", diagnostic.Id);
        Assert.Contains("'selectedPerson' is read in the handler 'SaveAsync' but set in 'Select'", diagnostic.GetMessage());
        var position = diagnostic.Location.GetMappedLineSpan();
        Assert.EndsWith("ReadmeStaleState.razor", position.Path);
        var line = File.ReadAllLines(position.Path)[position.StartLinePosition.Line];
        Assert.Contains("update.ApplyTo(selectedPerson)", line);
    }

    [Theory]
    [InlineData("ReadmeWorking")]
    [InlineData("RebuiltState")]
    [InlineData("ResetState")]
    [InlineData("LoadedPerRequest")]
    [InlineData("PlainHtml")]
    public async Task State_the_request_sets_or_that_no_emblazor_handler_reads_is_not_reported(string component) =>
        Assert.Empty(await AnalyzeAsync(component));

    [Fact]
    public async Task A_counter_incremented_by_a_button_handler_is_reported()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("Counter"));

        Assert.Contains("an earlier request to 'Click'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task Reads_in_helper_methods_and_properties_a_handler_calls_are_reported()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("HelperReads"));

        Assert.Contains("'selected' is read in the handler 'Delete' but set in 'Select'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task State_behind_a_propertys_accessors_is_tracked()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("PropertyAccessors"));

        Assert.Contains("'_title' is read in the handler 'Save' but set in 'Title'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task A_readonly_collection_another_handler_adds_to_is_reported()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("CollectionMutation"));

        Assert.Contains("'selectedIds' is read in the handler 'Delete' but set in 'Select'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task State_read_by_a_provider_and_set_by_a_handler_is_reported()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("StaleProvider"));

        Assert.Contains("'archived' is read in the handler 'LoadPeople' but set in 'ShowArchived'", diagnostic.GetMessage());
    }

    [Fact]
    public async Task State_in_a_base_component_is_tracked()
    {
        var messages = (await AnalyzeAsync("InheritedState")).Select(d => d.GetMessage()).Order().ToList();

        Assert.Collection(messages,
            message => Assert.Contains("'_selected' is read in the handler 'Save' but set in 'Select'", message),
            message => Assert.Contains("'Page' is read in the handler 'Save' but set in 'Next'", message));
    }

    [Fact]
    public async Task A_render_mode_on_a_component_with_server_actions_is_reported()
    {
        var diagnostic = Assert.Single(await AnalyzeAsync("InteractiveActions"));

        Assert.Equal("EMB0002", diagnostic.Id);
        Assert.Contains("'InteractiveActions' has a render mode", diagnostic.GetMessage());
        Assert.EndsWith("InteractiveActions.razor", diagnostic.Location.GetMappedLineSpan().Path);
    }

    [Fact]
    public async Task A_render_mode_on_a_component_without_server_actions_is_not_reported() =>
        Assert.Empty(await AnalyzeAsync("InteractiveDisplay"));

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string component)
    {
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var fixtures = Path.Combine(AppContext.BaseDirectory, "AnalyzerFixtures");
        var sources = Directory.GetFiles(fixtures, "*.cs")
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path, cancellationToken: cancellation))
            .Where(tree => BelongsTo(tree, component, cancellation))
            .Append(CSharpSyntaxTree.ParseText(
                "global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading.Tasks;",
                cancellationToken: cancellation));

        var compilation = CSharpCompilation.Create(
            "Consumer",
            sources,
            References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics(cancellation).Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors.Select(e => $"{e}").Prepend(string.Join(' ', Directory.GetFiles(fixtures).Select(Path.GetFileName)))));
        Assert.Contains(compilation.GetSymbolsWithName(component, SymbolFilter.Type, cancellation), _ => true);

        var analysis = compilation.WithAnalyzers([new StateAcrossRequestsAnalyzer(), new RenderModeAnalyzer()]);
        var diagnostics = await analysis.GetAllDiagnosticsAsync(cancellation);
        Assert.DoesNotContain(diagnostics, d => d.Id == "AD0001");
        return [.. diagnostics.Where(d => d.Id.StartsWith("EMB", StringComparison.Ordinal))];
    }

    // By the class a generated file declares, not its name: how many files Razor writes for a component depends on the SDK.
    private static bool BelongsTo(SyntaxTree tree, string component, CancellationToken cancellation) =>
        !tree.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)
        || tree.GetRoot(cancellation).DescendantNodes().OfType<ClassDeclarationSyntax>().Any(c => c.Identifier.Text == component || c.Identifier.Text == "_Imports");

    private static IEnumerable<MetadataReference> References()
    {
        var platform = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return platform
            .Where(path => Path.GetFileNameWithoutExtension(path) != typeof(AnalyzedPerson).Assembly.GetName().Name)
            .Concat([typeof(ComponentBase).Assembly.Location, typeof(EButton).Assembly.Location])
            .Distinct()
            .Select(path => MetadataReference.CreateFromFile(path));
    }
}
