namespace KindlingUI;

public enum TreeSelectionMode
{
    None,
    Single,
    Multiple,
}

/// <summary>Loads the children of a node that <c>ChildrenOf</c> left unloaded, on the server, by the node's key.</summary>
public delegate ValueTask<IEnumerable<TItem>> KTreeChildrenProvider<TItem>(KTreeChildrenRequest request);

/// <summary>Which node to load children for. Everything comes from the request, never from an earlier render.</summary>
public sealed record KTreeChildrenRequest
{
    /// <summary>The node's key, converted to the type of the tree's <c>Key</c> expression.</summary>
    public required object Key { get; init; }

    public CancellationToken CancellationToken { get; init; }
}

/// <summary>The selected nodes of a tree. <see cref="Keys"/> are converted to the tree's key type.</summary>
public sealed record TreeSelection(IReadOnlyList<object> Keys);
