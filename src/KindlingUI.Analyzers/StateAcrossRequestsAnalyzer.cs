using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace KindlingUI.Analyzers;

/// <summary>
/// KUI0001: a KindlingUI event handler runs on a fresh instance of the component, built for that one request.
/// A field the handler reads is only meaningful if the same request sets it: in the constructor, an initializer,
/// <c>OnInitialized</c>/<c>OnParametersSet</c>, or the handler itself. A field set anywhere else (another handler,
/// <c>OnAfterRender</c>) holds its default when the handler runs.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StateAcrossRequestsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "KUI0001";

    private const string KindlingAssembly = "KindlingUI";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Event handler reads state from an earlier request",
        messageFormat: "'{0}' is read in the event handler '{1}' but set in '{2}', which runs on a different request. Each interaction builds the component again, so load the value from the request instead (a key, a route value or the query string).",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "KindlingUI runs every event handler on a new request with a newly constructed component. Fields assigned by other handlers or after rendering are not there when the handler runs.",
        helpLinkUri: "https://github.com/lucashutyler/kindling-ui#the-one-rule-consumers-need-to-know");

    private static readonly ImmutableHashSet<string> PerRequestMethods = ImmutableHashSet.Create(
        "OnInitialized", "OnInitializedAsync", "OnParametersSet", "OnParametersSetAsync", "SetParametersAsync");

    private static readonly ImmutableHashSet<string> PerRequestAttributes = ImmutableHashSet.Create(
        "ParameterAttribute", "CascadingParameterAttribute", "InjectAttribute",
        "SupplyParameterFromQueryAttribute", "SupplyParameterFromFormAttribute");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        // Razor components are source-generated, so their code is analyzed like any other.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var componentBase = start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.ComponentBase");
            var factory = start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Components.EventCallbackFactory");
            if (componentBase is null || factory is null)
            {
                return;
            }

            start.RegisterSymbolStartAction(symbolStart =>
            {
                var type = (INamedTypeSymbol)symbolStart.Symbol;
                if (!DerivesFrom(type, componentBase))
                {
                    return;
                }

                var state = new ComponentState(type);
                symbolStart.RegisterOperationAction(op => state.Record(op, factory), OperationKind.FieldReference, OperationKind.PropertyReference, OperationKind.Invocation);
                symbolStart.RegisterSymbolEndAction(end => state.Report(end));
            }, SymbolKind.NamedType);
        });
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class ComponentState(INamedTypeSymbol type)
    {
        private readonly ConcurrentBag<(ISymbol Member, IMethodSymbol Method, Location Location, bool ReadsBeforeWriting)> _reads = new();
        private readonly ConcurrentBag<(ISymbol Member, ISymbol Writer)> _writes = new();
        private readonly ConcurrentBag<(IMethodSymbol Caller, IMethodSymbol Callee)> _calls = new();
        private readonly ConcurrentDictionary<IMethodSymbol, byte> _handlers = new(SymbolEqualityComparer.Default);

        public void Record(OperationAnalysisContext context, INamedTypeSymbol factory)
        {
            switch (context.Operation)
            {
                case IInvocationOperation invocation:
                    RecordInvocation(context, invocation, factory);
                    break;
                case IMemberReferenceOperation reference when IsTrackedState(reference.Member) && reference.Instance is IInstanceReferenceOperation:
                    RecordMemberReference(context, reference);
                    break;
            }
        }

        private void RecordInvocation(OperationAnalysisContext context, IInvocationOperation invocation, INamedTypeSymbol factory)
        {
            if (context.ContainingSymbol is IMethodSymbol caller && invocation.Instance is IInstanceReferenceOperation
                && SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, type))
            {
                _calls.Add((caller, invocation.TargetMethod));
            }

            if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, factory)
                || !invocation.TargetMethod.Name.StartsWith("Create", System.StringComparison.Ordinal)
                || !TargetsKindlingComponent(invocation, context))
            {
                return;
            }

            foreach (var argument in invocation.Arguments.Skip(1))
            {
                foreach (var handler in HandlersIn(argument.Value))
                {
                    _handlers.TryAdd(handler, 0);
                }
            }
        }

        private IEnumerable<IMethodSymbol> HandlersIn(IOperation value)
        {
            foreach (var operation in value.DescendantsAndSelf())
            {
                switch (operation)
                {
                    case IMethodReferenceOperation reference when SymbolEqualityComparer.Default.Equals(reference.Method.ContainingType, type):
                        yield return reference.Method.OriginalDefinition;
                        break;
                    case IInvocationOperation call when call.Instance is IInstanceReferenceOperation
                        && SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType, type):
                        yield return call.TargetMethod.OriginalDefinition;
                        break;
                }
            }
        }

        private static bool TargetsKindlingComponent(IInvocationOperation create, OperationAnalysisContext context)
        {
            if (create.TargetMethod.TypeArguments.Any(IsFromKindling))
            {
                return true;
            }

            // Razor passes a parameter as AddComponentParameter(sequence, nameof(KButton.OnClick), value).
            var parameterCall = create.Syntax.Ancestors().OfType<InvocationExpressionSyntax>()
                .FirstOrDefault(call => call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "AddComponentParameter" or "AddAttribute" });
            if (parameterCall is null || parameterCall.ArgumentList.Arguments.Count < 3
                || parameterCall.ArgumentList.Arguments[1].Expression is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } } nameOf)
            {
                return false;
            }

            var model = create.SemanticModel ?? context.Compilation.GetSemanticModel(create.Syntax.SyntaxTree);
            var member = model.GetSymbolInfo(nameOf.ArgumentList.Arguments[0].Expression, context.CancellationToken).Symbol;
            return member is not null && IsFromKindling(member.ContainingType);
        }

        private static bool IsFromKindling(ITypeSymbol? candidate) => candidate switch
        {
            null => false,
            INamedTypeSymbol named => named.ContainingAssembly?.Name == KindlingAssembly || named.TypeArguments.Any(IsFromKindling),
            _ => candidate.ContainingAssembly?.Name == KindlingAssembly,
        };

        private void RecordMemberReference(OperationAnalysisContext context, IMemberReferenceOperation reference)
        {
            var member = reference.Member;
            switch (reference.Parent)
            {
                case ISimpleAssignmentOperation assignment when assignment.Target == reference:
                    _writes.Add((member, context.ContainingSymbol));
                    return;
                case ICompoundAssignmentOperation compound when compound.Target == reference:
                case ICoalesceAssignmentOperation coalesce when coalesce.Target == reference:
                case IIncrementOrDecrementOperation:
                    _writes.Add((member, context.ContainingSymbol));
                    if (context.ContainingSymbol is IMethodSymbol updater)
                    {
                        _reads.Add((member, updater.OriginalDefinition, reference.Syntax.GetLocation(), true));
                    }

                    return;
                case INameOfOperation:
                    return;
            }

            if (context.ContainingSymbol is IMethodSymbol method)
            {
                _reads.Add((member, method.OriginalDefinition, reference.Syntax.GetLocation(), false));
            }
        }

        private bool IsTrackedState(ISymbol member)
        {
            if (member.IsStatic || !SymbolEqualityComparer.Default.Equals(member.ContainingType, type)
                || member.GetAttributes().Any(a => a.AttributeClass is { } attribute && PerRequestAttributes.Contains(attribute.Name)))
            {
                return false;
            }

            return member switch
            {
                IFieldSymbol field => !field.IsConst && !field.IsReadOnly && field.AssociatedSymbol is null,
                IPropertySymbol property => property.SetMethod is not null && IsAutoProperty(property),
                _ => false,
            };
        }

        private bool IsAutoProperty(IPropertySymbol property) =>
            type.GetMembers().OfType<IFieldSymbol>().Any(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, property));

        public void Report(SymbolAnalysisContext context)
        {
            if (_handlers.IsEmpty)
            {
                return;
            }

            var perRequest = PerRequestMethodsOf();
            var writesByMember = _writes
                .Where(w => w.Writer is not IMethodSymbol writer || !perRequest.Contains(writer.OriginalDefinition))
                .Where(w => w.Writer is IMethodSymbol { MethodKind: not MethodKind.Constructor, Name: not "BuildRenderTree" })
                .GroupBy(w => w.Member, SymbolEqualityComparer.Default)
                .ToDictionary(g => g.Key!, g => g.Select(w => (IMethodSymbol)w.Writer.OriginalDefinition).Distinct<IMethodSymbol>(SymbolEqualityComparer.Default).ToList(), SymbolEqualityComparer.Default);

            var reported = new HashSet<string>();
            foreach (var read in _reads.OrderBy(r => r.Location.SourceSpan.Start))
            {
                if (!_handlers.ContainsKey(read.Method) || !writesByMember.TryGetValue(read.Member, out var writers))
                {
                    continue;
                }

                var elsewhere = writers.FirstOrDefault(w => !SymbolEqualityComparer.Default.Equals(w, read.Method));
                var writer = elsewhere ?? (read.ReadsBeforeWriting ? read.Method : null);
                if (writer is null || !reported.Add(read.Member.Name + "|" + read.Method.ToDisplayString()))
                {
                    continue;
                }

                var setIn = SymbolEqualityComparer.Default.Equals(writer, read.Method) ? $"an earlier request to '{writer.Name}'" : writer.Name;
                context.ReportDiagnostic(Diagnostic.Create(Rule, read.Location, read.Member.Name, read.Method.Name, setIn));
            }
        }

        private HashSet<IMethodSymbol> PerRequestMethodsOf()
        {
            var result = new HashSet<IMethodSymbol>(type.GetMembers().OfType<IMethodSymbol>()
                .Where(m => m.MethodKind == MethodKind.Constructor || (m.IsOverride && PerRequestMethods.Contains(m.Name))), SymbolEqualityComparer.Default);

            var calls = _calls.ToList();
            bool added;
            do
            {
                added = false;
                foreach (var (caller, callee) in calls)
                {
                    if (result.Contains(caller.OriginalDefinition) && result.Add(callee.OriginalDefinition))
                    {
                        added = true;
                    }
                }
            }
            while (added);

            return result;
        }
    }
}
