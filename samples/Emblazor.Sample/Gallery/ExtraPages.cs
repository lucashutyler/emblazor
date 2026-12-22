using System.Reflection;

namespace Emblazor.Sample.Gallery;

/// <summary>An assembly with pages besides the gallery's own. The tests register their probe pages this way.</summary>
public sealed record ExtraPages(Assembly Assembly);
