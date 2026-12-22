using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Emblazor.Analyzers;

/// <summary>Recognizes, in Razor's generated code, what a component hands to Emblazor to call on a later request.</summary>
internal static class EmblazorSymbols
{
    private const string EmblazorAssembly = "Emblazor";

    public static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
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

    /// <summary>An <c>EventCallback</c> created for one of Emblazor's <c>On...</c> events.</summary>
    public static bool IsEmblazorCallback(IInvocationOperation invocation, INamedTypeSymbol factory, Compilation compilation, CancellationToken cancellation)
    {
        var method = invocation.TargetMethod;
        if (!SymbolEqualityComparer.Default.Equals(method.ContainingType, factory)
            || !method.Name.StartsWith("Create", System.StringComparison.Ordinal))
        {
            return false;
        }

        if (method.TypeArguments.Any(IsFromEmblazor))
        {
            return true;
        }

        // Razor passes a parameter as AddComponentParameter(sequence, nameof(EButton.OnClick), value).
        var parameterCall = invocation.Syntax.Ancestors().OfType<InvocationExpressionSyntax>()
            .FirstOrDefault(call => call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "AddComponentParameter" or "AddAttribute" });
        if (parameterCall is null || parameterCall.ArgumentList.Arguments.Count < 3
            || parameterCall.ArgumentList.Arguments[1].Expression is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } } nameOf)
        {
            return false;
        }

        var model = invocation.SemanticModel ?? compilation.GetSemanticModel(invocation.Syntax.SyntaxTree);
        var parameter = model.GetSymbolInfo(nameOf.ArgumentList.Arguments[0].Expression, cancellation).Symbol;
        return parameter is not null && parameter.Name.StartsWith("On", System.StringComparison.Ordinal) && IsFromEmblazor(parameter.ContainingType);
    }

    /// <summary>
    /// A delegate Emblazor calls to load data: its own provider delegates, or a <c>Func</c> returning a task of one
    /// of its types, such as a <c>DocumentProvider</c>. Functions used while rendering, such as <c>RowClass</c>, don't count.
    /// </summary>
    public static bool IsEmblazorProvider(ITypeSymbol? type) => type is INamedTypeSymbol { TypeKind: TypeKind.Delegate } named
        && (named.ContainingAssembly?.Name == EmblazorAssembly
            || (named.DelegateInvokeMethod?.ReturnType is INamedTypeSymbol { Name: "Task" or "ValueTask" } task && task.TypeArguments.Any(IsFromEmblazor)));

    private static bool IsFromEmblazor(ITypeSymbol? candidate) => candidate switch
    {
        null => false,
        INamedTypeSymbol named => named.ContainingAssembly?.Name == EmblazorAssembly || named.TypeArguments.Any(IsFromEmblazor),
        _ => candidate.ContainingAssembly?.Name == EmblazorAssembly,
    };
}
