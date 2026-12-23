using System.Linq.Expressions;
using Emblazor.Binding;

namespace Emblazor.Tests;

public sealed class AccessorTests
{
    private sealed record Owner(Person? Person);

    private sealed record Person(int Age, string[] Names);

    [Fact]
    public void A_property_chain_compiles_once_for_the_app()
    {
        var first = ValueAccessor.Getter<Owner>(o => o.Person!.Age);
        var second = ValueAccessor.Getter<Owner>(o => o.Person!.Age);

        Assert.Same(first, second);
        Assert.Equal(30, second(new Owner(new Person(30, []))));
        Assert.Null(second(new Owner(null)));
    }

    [Fact]
    public void An_expression_that_captures_a_value_is_never_shared()
    {
        Assert.Equal(31, Plus(1)(new Person(30, [])));
        Assert.Equal(32, Plus(2)(new Person(30, [])));

        static Func<Person, object?> Plus(int years) => ValueAccessor.Getter<Person>(p => p.Age + years);
    }

    [Fact]
    public void Indexes_are_read_from_captured_locals_members_and_expressions()
    {
        var people = new[] { new Person(30, ["Ada", "Grace"]) };
        var row = new { Index = 1 };
        var zero = 0;
        Expression<Func<string>> accessor = () => people[zero].Names[row.Index];
        Expression<Func<string>> computed = () => people[0].Names[row.Index - 1];

        Assert.Equal("people[0].Names[1]", AccessorText.Format(accessor));
        Assert.Equal("people[0].Names[0]", AccessorText.Format(computed));
    }
}
