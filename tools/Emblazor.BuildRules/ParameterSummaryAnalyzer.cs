using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Emblazor.BuildRules;

/// <summary>
/// Every public <c>[Parameter]</c> needs an XML summary, which the gallery's API tables and IntelliSense show.
/// CS1591 can't do this: it covers every public member or none of them.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ParameterSummaryAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "EMBDEV0001",
        title: "Public parameters need an XML summary",
        messageFormat: "The parameter '{0}.{1}' has no XML <summary>",
        category: "Documentation",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        // Parameters declared in a .razor @code block only exist in generated code.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.Property);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var property = (IPropertySymbol)context.Symbol;
        if (!IsVisible(property) || !property.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "Microsoft.AspNetCore.Components.ParameterAttribute"))
        {
            return;
        }

        var documentation = property.GetDocumentationCommentXml(cancellationToken: context.CancellationToken);
        if (documentation is null || !(documentation.Contains("<summary>") || documentation.Contains("<inheritdoc")))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, property.Locations[0], property.ContainingType.Name, property.Name));
        }
    }

    private static bool IsVisible(ISymbol symbol)
    {
        for (var current = symbol; current is not null and not INamespaceSymbol; current = current.ContainingSymbol)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }
}
