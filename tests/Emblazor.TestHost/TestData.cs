using System.Collections.Concurrent;
using Emblazor.Sample.Data;
using Microsoft.Extensions.Configuration;

namespace Emblazor.TestHost;

/// <summary>Everything the gallery and the probe pages store, as one test sees it.</summary>
public sealed class TestData
{
    private readonly Lazy<LedgerStore> _ledger;
    private readonly Lazy<EnumerationProbe> _enumeration;

    internal TestData(IConfiguration configuration)
    {
        _ledger = new(() => new LedgerStore(configuration));
        _enumeration = new(() => new EnumerationProbe(People));
    }

    public PeopleStore People { get; } = new();

    public DocumentStore Documents { get; } = new();

    public ImageStore Images { get; } = new();

    public LedgerStore Ledger => _ledger.Value;

    public EnumerationProbe Enumeration => _enumeration.Value;
}

/// <summary>One <see cref="TestData"/> per test, chosen by the header every request of that test carries.</summary>
public sealed class TestDataSets(IConfiguration configuration)
{
    public const string Header = "X-Test-Id";

    private readonly ConcurrentDictionary<string, TestData> _sets = new(StringComparer.Ordinal);

    public TestData For(string testId) => _sets.GetOrAdd(testId, _ => new TestData(configuration));
}
