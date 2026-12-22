using System.Collections;
using System.Linq.Expressions;

namespace Emblazor.Tests;

/// <summary>
/// Stands in for a database query: it isn't a collection in memory, so it promises no order, and it counts
/// every time a caller blocks on it.
/// </summary>
public sealed class DatabaseQuery<T> : IOrderedQueryable<T>, IAsyncEnumerable<T>, IQueryProvider
{
    private readonly Table _table;

    public DatabaseQuery(IEnumerable<T> rows)
    {
        Expression = Expression.Constant(this);
        _table = new Table(Expression, rows.AsQueryable());
    }

    private DatabaseQuery(Expression expression, object table)
    {
        Expression = expression;
        _table = (Table)table;
    }

    public int BlockingCalls => _table.BlockingCalls;

    public Type ElementType => typeof(T);

    public Expression Expression { get; }

    public IQueryProvider Provider => this;

    public IQueryable CreateQuery(Expression expression) => throw new NotSupportedException();

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new DatabaseQuery<TElement>(expression, _table);

    public object? Execute(Expression expression) => throw new NotSupportedException();

    public TResult Execute<TResult>(Expression expression)
    {
        _table.BlockingCalls++;
        return _table.Rows.Provider.Execute<TResult>(_table.InMemory(expression));
    }

    public IEnumerator<T> GetEnumerator()
    {
        _table.BlockingCalls++;
        return Results().GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public async IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        foreach (var row in Results())
        {
            yield return row;
        }
    }

    private IQueryable<T> Results() => _table.Rows.Provider.CreateQuery<T>(_table.InMemory(Expression));
}

internal sealed class Table(Expression root, IQueryable rows) : ExpressionVisitor
{
    public IQueryable Rows => rows;

    public int BlockingCalls { get; set; }

    public Expression InMemory(Expression query) => Visit(query)!;

    public override Expression? Visit(Expression? node) => node == root ? rows.Expression : base.Visit(node);
}
