using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Emblazor.Analyzers;

/// <summary>
/// EMB0001: an Emblazor handler runs on a fresh instance of the component, built for that one request.
/// State the handler reads is only meaningful if the same request sets it: in an initializer,
/// <c>OnInitialized</c>/<c>OnParametersSet</c>, or the handler itself. State set anywhere else (another handler,
/// <c>OnAfterRender</c>) holds its default when the handler runs.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StateAcrossRequestsAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "EMB0001";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Handler reads state from an earlier request",
        messageFormat: "'{0}' is read in the handler '{1}' but set in '{2}', which runs on a different request. Each interaction builds the component again, so load the value from the request instead (a key, a route value or the query string).",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Emblazor runs every handler on a new request with a newly constructed component. Fields assigned or collections changed by other handlers, or after rendering, are not there when the handler runs.",
        helpLinkUri: "https://github.com/lucashutyler/emblazor/blob/main/docs/analyzers/EMB0001.md");

    private static readonly ImmutableHashSet<string> PerRequestMethods = ImmutableHashSet.Create(
        "OnInitialized", "OnInitializedAsync", "OnParametersSet", "OnParametersSetAsync", "SetParametersAsync");

    private static readonly ImmutableHashSet<string> PerRequestAttributes = ImmutableHashSet.Create(
        "ParameterAttribute", "CascadingParameterAttribute", "InjectAttribute",
        "SupplyParameterFromQueryAttribute", "SupplyParameterFromFormAttribute");

    private static readonly ImmutableHashSet<string> Mutators = ImmutableHashSet.Create(
        "Add", "AddFirst", "AddLast", "AddRange", "Append", "AppendLine", "Clear", "Dequeue", "Enqueue", "ExceptWith",
        "Insert", "InsertRange", "IntersectWith", "Pop", "Push", "Remove", "RemoveAll", "RemoveAt", "RemoveFirst",
        "RemoveLast", "RemoveRange", "RemoveWhere", "Reverse", "Sort", "SymmetricExceptWith", "TryAdd", "TryDequeue",
        "TryPop", "UnionWith");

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

            // A handler inherited from a base component is seen once for the base and again for each subclass.
            var reported = new ConcurrentDictionary<(Location, string), bool>();
            start.RegisterSymbolStartAction(symbolStart =>
            {
                var type = (INamedTypeSymbol)symbolStart.Symbol;
                if (!EmblazorSymbols.DerivesFrom(type, componentBase))
                {
                    return;
                }

                var state = new ComponentState(type, componentBase, factory, start.Compilation);
                symbolStart.RegisterOperationAction(
                    op => state.Record(op.Operation, op.ContainingSymbol, op.CancellationToken),
                    OperationKind.FieldReference, OperationKind.PropertyReference, OperationKind.Invocation,
                    OperationKind.MethodReference, OperationKind.DelegateCreation);
                symbolStart.RegisterSymbolEndAction(end => state.Report(end, reported));
            }, SymbolKind.NamedType);
        });
    }

    private enum Change
    {
        Assign,
        Accumulate,
        Mutate,
    }

    private readonly record struct Read(ISymbol Member, IMethodSymbol Method, Location Location, bool Accumulates);

    private readonly record struct Write(ISymbol Member, IMethodSymbol Method, Location Location, Change Change);

    private sealed class ComponentState
    {
        private readonly ConcurrentBag<Read> _reads = new();
        private readonly ConcurrentBag<Write> _writes = new();
        private readonly ConcurrentBag<(IMethodSymbol Caller, IMethodSymbol Callee)> _calls = new();
        private readonly ConcurrentDictionary<IMethodSymbol, bool> _handlers = new(SymbolEqualityComparer.Default);
        private readonly INamedTypeSymbol _type;
        private readonly INamedTypeSymbol _factory;
        private readonly Compilation _compilation;

        /// <summary>The component and the base classes between it and <c>ComponentBase</c>.</summary>
        private readonly List<INamedTypeSymbol> _types = new();

        public ComponentState(INamedTypeSymbol type, INamedTypeSymbol componentBase, INamedTypeSymbol factory, Compilation compilation)
        {
            _type = type;
            _factory = factory;
            _compilation = compilation;
            for (var current = type; current is not null && !SymbolEqualityComparer.Default.Equals(current, componentBase); current = current.BaseType)
            {
                _types.Add(current.OriginalDefinition);
            }
        }

        public void Record(IOperation operation, ISymbol containingSymbol, System.Threading.CancellationToken cancellation)
        {
            var method = (containingSymbol as IMethodSymbol)?.OriginalDefinition;
            switch (operation)
            {
                case IInvocationOperation invocation:
                    if (method is not null && invocation.Instance is IInstanceReferenceOperation && IsOwn(invocation.TargetMethod))
                    {
                        _calls.Add((method, invocation.TargetMethod.OriginalDefinition));
                    }

                    if (EmblazorSymbols.IsEmblazorCallback(invocation, _factory, _compilation, cancellation))
                    {
                        foreach (var argument in invocation.Arguments.Skip(1))
                        {
                            AddHandlers(argument.Value);
                        }
                    }

                    break;
                case IDelegateCreationOperation creation when EmblazorSymbols.IsEmblazorProvider(creation.Type):
                    AddHandlers(creation);
                    break;
                case IMethodReferenceOperation reference:
                    if (method is not null && method.Name != "BuildRenderTree" && reference.Instance is IInstanceReferenceOperation && IsOwn(reference.Method))
                    {
                        _calls.Add((method, reference.Method.OriginalDefinition));
                    }

                    break;
                case IMemberReferenceOperation reference when method is not null && reference.Instance is IInstanceReferenceOperation:
                    if (IsTrackedState(reference.Member))
                    {
                        RecordStateReference(reference, method);
                    }
                    else if (reference.Member is IPropertySymbol property && IsOwn(property))
                    {
                        var assigned = reference.Parent is ISimpleAssignmentOperation assignment && assignment.Target == reference;
                        var accessor = assigned ? property.SetMethod : property.GetMethod;
                        if (accessor is not null)
                        {
                            _calls.Add((method, accessor.OriginalDefinition));
                        }
                    }

                    break;
            }
        }

        private bool IsOwn(ISymbol member) => _types.Contains(member.ContainingType.OriginalDefinition, SymbolEqualityComparer.Default);

        private void AddHandlers(IOperation value)
        {
            foreach (var operation in value.DescendantsAndSelf())
            {
                switch (operation)
                {
                    case IMethodReferenceOperation reference when IsOwn(reference.Method):
                        _handlers.TryAdd(reference.Method.OriginalDefinition, true);
                        break;
                    case IInvocationOperation call when call.Instance is IInstanceReferenceOperation && IsOwn(call.TargetMethod):
                        _handlers.TryAdd(call.TargetMethod.OriginalDefinition, true);
                        break;
                }
            }
        }

        private void RecordStateReference(IMemberReferenceOperation reference, IMethodSymbol method)
        {
            var member = reference.Member.OriginalDefinition;
            var location = reference.Syntax.GetLocation();
            switch (reference.Parent)
            {
                case ISimpleAssignmentOperation assignment when assignment.Target == reference:
                    var usesItself = assignment.Value.DescendantsAndSelf().OfType<IMemberReferenceOperation>()
                        .Any(r => SymbolEqualityComparer.Default.Equals(r.Member.OriginalDefinition, member));
                    _writes.Add(new(member, method, location, usesItself ? Change.Accumulate : Change.Assign));
                    if (usesItself)
                    {
                        _reads.Add(new(member, method, location, Accumulates: true));
                    }

                    return;
                case ICoalesceAssignmentOperation coalesce when coalesce.Target == reference:
                case IArgumentOperation { Parameter.RefKind: RefKind.Out }:
                case ITupleOperation { Parent: IDeconstructionAssignmentOperation deconstruction } tuple when deconstruction.Target == tuple:
                    _writes.Add(new(member, method, location, Change.Assign));
                    return;
                case ICompoundAssignmentOperation compound when compound.Target == reference:
                case IIncrementOrDecrementOperation:
                    _writes.Add(new(member, method, location, Change.Accumulate));
                    _reads.Add(new(member, method, location, Accumulates: true));
                    return;
                case INameOfOperation:
                    return;
            }

            if (IsMutated(reference, out var clears))
            {
                _writes.Add(new(member, method, location, clears ? Change.Assign : Change.Mutate));
                if (clears)
                {
                    return;
                }
            }

            // Razor's own reads, to render the value or to bind it, aren't a handler's.
            _reads.Add(new(member, method, location, Accumulates: false));
        }

        private static bool IsMutated(IMemberReferenceOperation reference, out bool clears)
        {
            clears = false;
            switch (reference.Parent)
            {
                case IInvocationOperation call when call.Instance == reference:
                    return IsMutator(call, out clears);
                case IConditionalAccessOperation { WhenNotNull: IInvocationOperation call } access when access.Operation == reference:
                    return IsMutator(call, out clears);
                case IPropertyReferenceOperation { Property.IsIndexer: true } element when element.Instance == reference:
                    return IsAssigned(element);
                case IArrayElementReferenceOperation element when element.ArrayReference == reference:
                    return IsAssigned(element);
                default:
                    return false;
            }
        }

        private static bool IsMutator(IInvocationOperation call, out bool clears)
        {
            var declaring = call.TargetMethod.ContainingType;
            var mutates = Mutators.Contains(call.TargetMethod.Name)
                && declaring.ContainingNamespace?.ToDisplayString() != "System.Collections.Immutable"
                && (declaring.Name == "StringBuilder" || declaring.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_Collections_IEnumerable));
            clears = mutates && call.TargetMethod.Name == "Clear";
            return mutates;
        }

        private static bool IsAssigned(IOperation target) => target.Parent is IAssignmentOperation assignment && assignment.Target == target
            || target.Parent is IIncrementOrDecrementOperation;

        private bool IsTrackedState(ISymbol member)
        {
            if (member.IsStatic || !IsOwn(member)
                || member.GetAttributes().Any(a => a.AttributeClass is { } attribute && PerRequestAttributes.Contains(attribute.Name)))
            {
                return false;
            }

            return member switch
            {
                IFieldSymbol field => !field.IsConst && field.AssociatedSymbol is null,
                IPropertySymbol property => property.ContainingType.GetMembers().OfType<IFieldSymbol>()
                    .Any(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, property.OriginalDefinition)),
                _ => false,
            };
        }

        public void Report(SymbolAnalysisContext context, ConcurrentDictionary<(Location, string), bool> reported)
        {
            RecordBaseTypes(context.CancellationToken);
            if (_handlers.IsEmpty)
            {
                return;
            }

            var calls = _calls.ToLookup(c => c.Caller, c => c.Callee, SymbolEqualityComparer.Default);
            var perRequest = Reach(_types.SelectMany(t => t.GetMembers().OfType<IMethodSymbol>())
                .Where(m => m.IsOverride && PerRequestMethods.Contains(m.Name)), calls);
            var loadedPerRequest = new HashSet<ISymbol>(
                _writes.Where(w => perRequest.Contains(w.Method)).Select(w => w.Member), SymbolEqualityComparer.Default);
            var writes = _writes
                .Where(w => !perRequest.Contains(w.Method) && w.Method.MethodKind != MethodKind.Constructor && w.Method.Name != "BuildRenderTree")
                .OrderBy(w => w.Location.SourceSpan.Start)
                .ToLookup(w => w.Member, SymbolEqualityComparer.Default);
            var reads = _reads.OrderBy(r => r.Location.SourceSpan.Start).ToList();

            foreach (var handler in _handlers.Keys.OrderBy(h => h.Name, System.StringComparer.Ordinal))
            {
                var reach = Reach(new[] { handler }, calls);
                var members = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
                foreach (var read in reads)
                {
                    if (!reach.Contains(read.Method) || loadedPerRequest.Contains(read.Member) || AssignedBefore(read, writes[read.Member], reach))
                    {
                        continue;
                    }

                    var elsewhere = writes[read.Member].FirstOrDefault(w => !reach.Contains(w.Method)).Method;
                    var writer = elsewhere ?? (read.Accumulates ? read.Method : null);
                    if (writer is null || !members.Add(read.Member) || !reported.TryAdd((read.Location, handler.Name), true))
                    {
                        continue;
                    }

                    var setIn = reach.Contains(writer) ? $"an earlier request to '{handler.Name}'" : (writer.AssociatedSymbol ?? writer).Name;
                    context.ReportDiagnostic(Diagnostic.Create(Rule, read.Location, read.Member.Name, handler.Name, setIn));
                }
            }
        }

        private static bool AssignedBefore(Read read, IEnumerable<Write> writes, HashSet<IMethodSymbol> reach) =>
            writes.Any(w => w.Change == Change.Assign && reach.Contains(w.Method)
                && (!SymbolEqualityComparer.Default.Equals(w.Method, read.Method) || w.Location.SourceSpan.Start < read.Location.SourceSpan.Start));

        private static HashSet<IMethodSymbol> Reach(IEnumerable<IMethodSymbol> roots, ILookup<ISymbol?, IMethodSymbol> calls)
        {
            var result = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            var pending = new Stack<IMethodSymbol>(roots);
            while (pending.Count > 0)
            {
                var method = pending.Pop();
                if (!result.Add(method))
                {
                    continue;
                }

                foreach (var callee in calls[method])
                {
                    pending.Push(callee);
                }
            }

            return result;
        }

        /// <summary>Operation actions only visit the component's own members, so inherited ones are walked here.</summary>
        private void RecordBaseTypes(System.Threading.CancellationToken cancellation)
        {
            var inherited = _types.Where(t => !SymbolEqualityComparer.Default.Equals(t, _type.OriginalDefinition));
            foreach (var method in inherited.SelectMany(t => t.GetMembers().OfType<IMethodSymbol>()))
            {
                foreach (var reference in method.DeclaringSyntaxReferences)
                {
                    var syntax = reference.GetSyntax(cancellation);
#pragma warning disable RS1030 // No registered action gives operations for another type's members.
                    var body = _compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax, cancellation);
#pragma warning restore RS1030
                    foreach (var operation in body?.DescendantsAndSelf() ?? Enumerable.Empty<IOperation>())
                    {
                        Record(operation, method, cancellation);
                    }
                }
            }
        }
    }
}
