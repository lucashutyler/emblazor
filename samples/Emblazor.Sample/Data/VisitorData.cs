namespace Emblazor.Sample.Data;

/// <summary>One visitor's copy of everything the gallery stores, so visitors to a public gallery never see each other's changes.</summary>
public sealed class VisitorData(IConfiguration configuration)
{
    public PeopleStore People { get; } = new();

    public DocumentStore Documents { get; } = new();

    public LedgerStore Ledger { get; } = new(configuration);

    public ImageStore Images { get; } = new();

    internal long PostedBytes { get; set; }

    internal DateTimeOffset LastUsed { get; set; }
}

/// <summary>
/// How much the gallery keeps for its visitors. What a visitor has posted stands in for the size of their data, which
/// can't grow by much more than that.
/// </summary>
public sealed record VisitorLimits
{
    public int Visitors { get; init; } = 500;

    public long BytesPerVisitor { get; init; } = 50 * 1024 * 1024;

    public long TotalBytes { get; init; } = 400 * 1024 * 1024;

    public TimeSpan Idle { get; init; } = TimeSpan.FromHours(2);
}

/// <summary>Every visitor's data, in memory. Data that passes a limit is dropped, and its visitor starts over.</summary>
public sealed class VisitorDataSets(IConfiguration configuration, VisitorLimits limits, TimeProvider time)
{
    public const string Cookie = "emblazor-gallery-visitor";

    private const long UnknownLength = 1024 * 1024;

    private readonly Lock _gate = new();
    private readonly Dictionary<string, VisitorData> _sets = new(StringComparer.Ordinal);

    /// <summary>The data of the visitor who sent this request, who gets a cookie for it when they have none.</summary>
    public VisitorData For(HttpContext context)
    {
        var posted = HttpMethods.IsPost(context.Request.Method) ? context.Request.ContentLength ?? UnknownLength : 0;
        if (Guid.TryParseExact(context.Request.Cookies[Cookie], "N", out var known))
        {
            return For(known, posted);
        }

        var visitor = Guid.NewGuid();
        context.Response.Cookies.Append(Cookie, visitor.ToString("N"), new CookieOptions { IsEssential = true, SameSite = SameSiteMode.Lax, HttpOnly = true, Secure = context.Request.IsHttps });
        return For(visitor, posted);
    }

    public VisitorData For(Guid visitor, long posted)
    {
        var id = visitor.ToString("N");
        var now = time.GetUtcNow();
        lock (_gate)
        {
            foreach (var idle in _sets.Where(set => now - set.Value.LastUsed > limits.Idle).Select(set => set.Key).ToList())
            {
                _sets.Remove(idle);
            }

            if (!_sets.TryGetValue(id, out var data) || data.PostedBytes + posted > limits.BytesPerVisitor)
            {
                _sets[id] = data = new VisitorData(configuration);
            }

            data.PostedBytes += posted;
            data.LastUsed = now;
            while (_sets.Count > 1 && (_sets.Count > limits.Visitors || _sets.Values.Sum(set => set.PostedBytes) > limits.TotalBytes))
            {
                _sets.Remove(_sets.Where(set => set.Key != id).MinBy(set => set.Value.LastUsed).Key);
            }

            return data;
        }
    }
}
