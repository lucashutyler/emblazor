using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Emblazor.Analyzers;

/// <summary>
/// EMB0002: a component with a render mode hands Emblazor a handler or provider. The page renders, and the
/// failure only shows when someone uses the component, because server actions need static SSR.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RenderModeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "EMB0002";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Emblazor server actions don't run in an interactive render mode",
        messageFormat: "'{0}' has a render mode, but Emblazor's server actions and data providers run only during static server-side rendering. Remove @rendermode from '{0}'.",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Emblazor handles every interaction as an HTTP POST to a statically rendered page. In an interactive render mode the component renders, then fails when it's used.",
        helpLinkUri: "https://github.com/lucashutyler/emblazor/blob/main/docs/analyzers/EMB0002.md");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var renderMode = start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.RenderModeAttribute");
            var factory = start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.EventCallbackFactory");
            if (renderMode is null || factory is null)
            {
                return;
            }

            start.RegisterSymbolStartAction(symbolStart =>
            {
                var type = (INamedTypeSymbol)symbolStart.Symbol;
                if (!type.GetAttributes().Any(a => a.AttributeClass is { } attribute && EmblazorSymbols.DerivesFrom(attribute, renderMode)))
                {
                    return;
                }

                var uses = new ConcurrentBag<Location>();
                symbolStart.RegisterOperationAction(op =>
                {
                    var used = op.Operation switch
                    {
                        IInvocationOperation invocation => EmblazorSymbols.IsEmblazorCallback(invocation, factory, op.Compilation, op.CancellationToken),
                        IDelegateCreationOperation creation => EmblazorSymbols.IsEmblazorProvider(creation.Type),
                        _ => false,
                    };
                    if (used)
                    {
                        // Razor maps only the consumer's own expression back to the .razor file, not the call around it.
                        var written = op.Operation switch
                        {
                            IInvocationOperation invocation => invocation.Arguments[invocation.Arguments.Length - 1].Value,
                            var creation => ((IDelegateCreationOperation)creation).Target,
                        };
                        uses.Add(written.Syntax.GetLocation());
                    }
                }, OperationKind.Invocation, OperationKind.DelegateCreation);

                symbolStart.RegisterSymbolEndAction(end =>
                {
                    var first = uses.OrderBy(l => l.SourceSpan.Start).FirstOrDefault();
                    if (first is not null)
                    {
                        end.ReportDiagnostic(Diagnostic.Create(Rule, first, type.Name));
                    }
                });
            }, SymbolKind.NamedType);
        });
    }
}
