using System.Collections.Concurrent;

namespace KindlingUI.Sample.Data;

/// <summary>The sample's stand-in for a table of documents: an id, the stored bytes, and one save at a time per document.</summary>
public sealed class DocumentStore
{
    private readonly ConcurrentDictionary<string, Entry> _documents = new(StringComparer.Ordinal);

    public byte[] Read(string id, Func<byte[]> create) => Find(id, create).Content;

    /// <summary>
    /// Loads, changes and stores a document as one step, as a database transaction would. <paramref name="change"/>
    /// returns the new content, or null to leave it as it is.
    /// </summary>
    public void Update(string id, Func<byte[]> create, Func<byte[], byte[]?> change)
    {
        var entry = Find(id, create);
        lock (entry)
        {
            entry.Content = change(entry.Content) ?? entry.Content;
        }
    }

    private Entry Find(string id, Func<byte[]> create) => _documents.GetOrAdd(id, _ => new Entry(create()));

    private sealed class Entry(byte[] content)
    {
        public volatile byte[] Content = content;
    }
}
