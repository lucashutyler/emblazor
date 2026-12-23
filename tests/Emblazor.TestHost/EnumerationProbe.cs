using System.Collections;
using System.Linq.Expressions;

using Emblazor.Sample.Data;

namespace Emblazor.TestHost;

/// <summary>Counts how often a query actually runs, so tests can prove action requests never load data.</summary>
public sealed class EnumerationProbe(PeopleStore people)
{
    private int _count;

    public int Count => _count;

    public IQueryable<Person> Query() => new CountingQueryable<Person>(people.Query(), () => Interlocked.Increment(ref _count));

    private sealed class CountingQueryable<T>(IQueryable<T> inner, Action onEnumerate) : IOrderedQueryable<T>, IQueryProvider
    {
        public Type ElementType => inner.ElementType;

        public Expression Expression => inner.Expression;

        public IQueryProvider Provider => this;

        public IEnumerator<T> GetEnumerator()
        {
            onEnumerate();
            return inner.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public IQueryable CreateQuery(Expression expression) => inner.Provider.CreateQuery(expression);

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) =>
            new CountingQueryable<TElement>(inner.Provider.CreateQuery<TElement>(expression), onEnumerate);

        public object? Execute(Expression expression)
        {
            onEnumerate();
            return inner.Provider.Execute(expression);
        }

        public TResult Execute<TResult>(Expression expression)
        {
            onEnumerate();
            return inner.Provider.Execute<TResult>(expression);
        }
    }
}
