using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Emblazor.Binding;

namespace Emblazor;

/// <summary>
/// Builds the sort and filter expressions for server-side grid queries. Everything stays translatable by
/// LINQ providers such as EF Core: no client-side delegates, and filter terms are parameters, not constants.
/// </summary>
internal static class GridExpressions
{
    private static readonly MethodInfo StringToLower = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
    private static readonly MethodInfo StringContains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    /// <summary><c>x => (object)x.Id</c> becomes <c>x => x.Id</c>, so providers sort by the real type.</summary>
    public static LambdaExpression Unboxed(LambdaExpression expression)
    {
        var body = expression.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert && convert.Type == typeof(object))
        {
            body = convert.Operand;
        }

        return body == expression.Body ? expression : Expression.Lambda(body, expression.Parameters);
    }

    /// <summary>
    /// Whether the query returns rows in the same order every time: it sorts, or it reads a collection in memory.
    /// </summary>
    public static bool HasStableOrder(IQueryable source)
    {
        var expression = source.Expression;
        while (expression is MethodCallExpression { Arguments.Count: > 0 } call)
        {
            if (call.Method.DeclaringType == typeof(Queryable) && call.Method.Name is nameof(Queryable.OrderBy) or nameof(Queryable.OrderByDescending) or "Order" or "OrderDescending")
            {
                return true;
            }

            expression = call.Arguments[0];
        }

        return expression is ConstantExpression { Value: { } root } && root.GetType() is { IsGenericType: true } type
            && type.GetGenericTypeDefinition() == typeof(EnumerableQuery<>);
    }

    public static IQueryable<TItem> Sort<TItem>(IQueryable<TItem> source, LambdaExpression key, bool descending, bool thenBy)
    {
        var method = (thenBy, descending) switch
        {
            (false, false) => nameof(Queryable.OrderBy),
            (false, true) => nameof(Queryable.OrderByDescending),
            (true, false) => nameof(Queryable.ThenBy),
            (true, true) => nameof(Queryable.ThenByDescending),
        };

        var call = Expression.Call(typeof(Queryable), method, [typeof(TItem), key.ReturnType], source.Expression, Expression.Quote(key));
        return source.Provider.CreateQuery<TItem>(call);
    }

    /// <summary>
    /// Text matches case-insensitively anywhere in the value, as do an enum's display name and a boolean's yes/no.
    /// Numbers and dates match the values the term names (see <see cref="GridFilterTerm"/>), every other type one
    /// exact value; a term that isn't a value of the type matches nothing.
    /// </summary>
    public static IQueryable<TItem> Filter<TItem>(IQueryable<TItem> source, LambdaExpression value, string term, EmblazorStrings strings, string? format = null)
    {
        var body = value.Body;
        var type = Nullable.GetUnderlyingType(body.Type) ?? body.Type;
        var predicate = type switch
        {
            _ when type == typeof(string) => TextContains(body, term),
            { IsEnum: true } => EnumMatches(body, type, term),
            _ when type == typeof(bool) => BoolMatches(body, term, strings),
            _ when GridFilterTerm.Parse(term, type, format) is { } ranges => InRanges(body, ranges),
            _ => ValueEquals(body, type, term),
        };

        return source.Where(Expression.Lambda<Func<TItem, bool>>(predicate, value.Parameters));
    }

    private static Expression InRanges(Expression body, IReadOnlyList<GridFilterTerm.Range> ranges) =>
        ranges.Aggregate((Expression)Expression.Constant(false), (matches, range) =>
        {
            var low = ParameterOfType(range.Low, body.Type);
            var high = ParameterOfType(range.High, body.Type);
            var inRange = Expression.AndAlso(
                Expression.GreaterThanOrEqual(body, low),
                range.IncludesHigh ? Expression.LessThanOrEqual(body, high) : Expression.LessThan(body, high));
            return matches is ConstantExpression ? inRange : Expression.OrElse(matches, inRange);
        });

    private static Expression TextContains(Expression body, string term) =>
        Expression.AndAlso(
            Expression.NotEqual(body, Expression.Constant(null, typeof(string))),
            Expression.Call(Expression.Call(body, StringToLower), StringContains, Parameter(term.ToLowerInvariant())));

    private static Expression EnumMatches(Expression body, Type enumType, string term)
    {
        var matches = Enum.GetValues(enumType).Cast<Enum>()
            .Where(e => EnumText.Display(e).Contains(term, StringComparison.CurrentCultureIgnoreCase) || e.ToString().Equals(term, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (matches.Length == 0)
        {
            return Expression.Constant(false);
        }

        var array = Array.CreateInstance(body.Type, matches.Length);
        for (var i = 0; i < matches.Length; i++)
        {
            array.SetValue(matches[i], i);
        }

        return Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [body.Type], ParameterOfType(array, array.GetType()), body);
    }

    private static Expression BoolMatches(Expression body, string term, EmblazorStrings strings)
    {
        var yes = strings.Yes.Contains(term, StringComparison.CurrentCultureIgnoreCase) || term.Equals("true", StringComparison.OrdinalIgnoreCase);
        var no = strings.No.Contains(term, StringComparison.CurrentCultureIgnoreCase) || term.Equals("false", StringComparison.OrdinalIgnoreCase);
        Expression matches = Expression.Constant(false);
        if (yes)
        {
            matches = Expression.Equal(body, ParameterOfType(true, body.Type));
        }

        if (no)
        {
            var isNo = Expression.Equal(body, ParameterOfType(false, body.Type));
            matches = yes ? Expression.OrElse(matches, isNo) : isNo;
        }

        return matches;
    }

    private static Expression ValueEquals(Expression body, Type type, string term) =>
        ParseExact(type, term) is { } value
            ? Expression.Equal(body, ParameterOfType(value, body.Type))
            : Expression.Constant(false);

    private static object? ParseExact(Type type, string term)
    {
        var culture = CultureInfo.CurrentCulture;
        if (type == typeof(TimeOnly))
        {
            return TimeOnly.TryParse(term, culture, out var time) ? time : null;
        }

        if (type == typeof(TimeSpan))
        {
            return TimeSpan.TryParse(term, culture, out var span) ? span : null;
        }

        return ValueConverter.TryConvert(term, type, out var value) ? value : null;
    }

    private static Expression Parameter(string value) => ParameterOfType(value, typeof(string));

    /// <summary>A captured value rather than a constant, so EF Core sends it as a SQL parameter.</summary>
    private static Expression ParameterOfType(object value, Type type)
    {
        var holder = Activator.CreateInstance(typeof(Captured<>).MakeGenericType(type), value)!;
        return Expression.Property(Expression.Constant(holder), "Value");
    }

    private sealed class Captured<T>(T value)
    {
        public T Value { get; } = value;
    }
}
