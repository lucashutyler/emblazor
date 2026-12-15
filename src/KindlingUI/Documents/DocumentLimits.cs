namespace KindlingUI.Documents;

/// <summary>The provisional numbers of ADRs 0012 and 0013, in one place so measurements can change them.</summary>
internal static class DocumentLimits
{
    public const int MaxWriters = 32;
    public const int MaxLogEntries = 500;
    public const int MaxLogBytes = 1024 * 1024;
    public const int MaxLoggedOperationBytes = 64 * 1024;
    public const int MaxChangeSetBytes = 1024 * 1024;
    public const int MaxOperations = 10_000;
    public const int MaxReportedDrops = 200;
    public const int MaxRangeCells = 20_000;
    public const int MaxTextLength = 32_767;
    public const int MaxEmbeddedBytes = 256 * 1024;

    public static readonly TimeSpan CheckOutLease = TimeSpan.FromSeconds(45);
}
