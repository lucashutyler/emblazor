using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Emblazor.Binding;

/// <summary>
/// A property chain from an item, such as <c>p => p.Address.City</c>: its name, getter and setter. Posted
/// field names are only ever matched against names built here from the consumer's own expressions.
/// </summary>
internal sealed class MemberPath<TItem, TValue>
{
    // Razor builds a new expression tree on every render, so parsing and compiling are cached by the
    // expression's text. Keys come from consumer code, never from requests, so the cache stays bounded.
    private static readonly ConcurrentDictionary<string, MemberPath<TItem, TValue>> Cache = new(StringComparer.Ordinal);

    private MemberPath(string name, PropertyInfo property, Func<TItem, TValue> getter, Action<TItem, TValue>? setter)
    {
        Name = name;
        Property = property;
        Getter = getter;
        Setter = setter;
    }

    public string Name { get; }

    /// <summary>The last property in the chain, whose attributes describe the field.</summary>
    public PropertyInfo Property { get; }

    public Func<TItem, TValue> Getter { get; }

    /// <summary>Null when the last property has no public setter.</summary>
    public Action<TItem, TValue>? Setter { get; }

    public FieldMetadata Metadata => FieldMetadata.For(Property);

    public static MemberPath<TItem, TValue> Parse(Expression<Func<TItem, TValue>> expression) =>
        Cache.GetOrAdd(expression.ToString(), static (_, e) => Build(e), expression);

    private static MemberPath<TItem, TValue> Build(Expression<Func<TItem, TValue>> expression)
    {
        var members = new Stack<PropertyInfo>();
        var node = StripConvert(expression.Body);
        while (node is MemberExpression { Member: PropertyInfo property } member)
        {
            members.Push(property);
            node = StripConvert(member.Expression);
        }

        if (node != expression.Parameters[0] || members.Count == 0)
        {
            throw new ArgumentException($"'{expression}' must be a property access like 'x => x.Name' or 'x => x.Address.City'.", nameof(expression));
        }

        var chain = members.ToArray();
        var name = string.Join('.', chain.Select(p => p.Name));
        var last = chain[^1];
        return new MemberPath<TItem, TValue>(name, last, BuildSafeGetter(expression.Parameters[0], chain), BuildSetter(expression, last));
    }

    /// <summary>Like the expression, but a null anywhere along the chain yields default instead of throwing.</summary>
    private static Func<TItem, TValue> BuildSafeGetter(ParameterExpression item, PropertyInfo[] chain)
    {
        var steps = new List<Expression> { item };
        foreach (var property in chain)
        {
            steps.Add(Expression.Property(steps[^1], property));
        }

        Expression body = Convert(steps[^1]);
        for (var i = steps.Count - 2; i >= 0; i--)
        {
            if (!steps[i].Type.IsValueType || Nullable.GetUnderlyingType(steps[i].Type) is not null)
            {
                body = Expression.Condition(
                    Expression.Equal(steps[i], Expression.Constant(null, steps[i].Type)),
                    Expression.Default(typeof(TValue)),
                    body);
            }
        }

        return Expression.Lambda<Func<TItem, TValue>>(body, item).Compile();

        static Expression Convert(Expression value) => value.Type == typeof(TValue) ? value : Expression.Convert(value, typeof(TValue));
    }

    private static Action<TItem, TValue>? BuildSetter(Expression<Func<TItem, TValue>> expression, PropertyInfo last)
    {
        if (last.SetMethod is not { IsPublic: true } || StripConvert(expression.Body) is not MemberExpression target)
        {
            return null;
        }

        var value = Expression.Parameter(typeof(TValue), "value");
        var assigned = value.Type == target.Type ? (Expression)value : Expression.Convert(value, target.Type);
        var lambda = Expression.Lambda<Action<TItem, TValue>>(Expression.Assign(target, assigned), expression.Parameters[0], value);
        return lambda.Compile();
    }

    private static Expression? StripConvert(Expression? node)
    {
        while (node is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert)
        {
            node = convert.Operand;
        }

        return node;
    }
}

internal static class ValueAccessor
{
    /// <summary>
    /// The getter for a lambda that yields any value. A property chain compiles once for the app. Anything else can
    /// capture values of this request, so it can't be shared, and is interpreted, which skips code generation.
    /// </summary>
    public static Func<TItem, object?> Getter<TItem>(Expression<Func<TItem, object?>> expression) =>
        IsPropertyChain(GridExpressions.Unboxed(expression))
            ? MemberPath<TItem, object?>.Parse(expression).Getter
            : expression.Compile(preferInterpretation: true);

    private static bool IsPropertyChain(LambdaExpression expression)
    {
        var node = expression.Body;
        while (node is MemberExpression { Member: PropertyInfo, Expression: { } owner })
        {
            node = owner;
        }

        return node != expression.Body && node == expression.Parameters[0];
    }
}

internal static class AccessorText
{
    /// <summary>
    /// A stable text form of a bound value's accessor, e.g. <c>Input.Address.City</c> for
    /// <c>() => Input.Address.City</c>. Used as the input's name, so it must be identical on every request.
    /// </summary>
    public static string Format(LambdaExpression expression)
    {
        var parts = new List<string>();
        var node = expression.Body;
        while (true)
        {
            switch (node)
            {
                case UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert:
                    node = convert.Operand;
                    continue;
                case MemberExpression { Expression: ConstantExpression } closure:
                    parts.Add(closure.Member.Name);
                    return Join(parts);
                case MemberExpression member:
                    parts.Add(member.Member.Name);
                    if (member.Expression is null)
                    {
                        return Join(parts);
                    }

                    node = member.Expression;
                    continue;
                case BinaryExpression { NodeType: ExpressionType.ArrayIndex } index:
                    parts.Add($"[{Evaluate(index.Right)}]");
                    node = index.Left;
                    continue;
                case MethodCallExpression { Method.Name: "get_Item", Arguments.Count: 1 } indexer when indexer.Object is not null:
                    parts.Add($"[{Evaluate(indexer.Arguments[0])}]");
                    node = indexer.Object;
                    continue;
                default:
                    return Join(parts);
            }
        }
    }

    private static string Join(List<string> parts)
    {
        var builder = new StringBuilder();
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            if (builder.Length > 0 && !parts[i].StartsWith('['))
            {
                builder.Append('.');
            }

            builder.Append(parts[i]);
        }

        return builder.ToString();
    }

    // This runs for every field on every render, so the usual captured locals and members are read by reflection,
    // and only the rest builds a delegate, an interpreted one.
    private static object? Evaluate(Expression expression) => expression switch
    {
        ConstantExpression constant => constant.Value,
        MemberExpression { Member: FieldInfo field } member => field.GetValue(Target(member)),
        MemberExpression { Member: PropertyInfo property } member when Nullable.GetUnderlyingType(property.DeclaringType!) is null =>
            property.GetValue(Target(member)),
        _ => Expression.Lambda(expression).Compile(preferInterpretation: true).DynamicInvoke(),
    };

    private static object? Target(MemberExpression member) => member.Expression is null ? null : Evaluate(member.Expression);
}
