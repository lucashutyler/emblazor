namespace KindlingUI.Sample.Gallery;

public enum DemoCategory
{
    Data,
    Documents,
    Forms,
    Actions,
    Overlays,
    Feedback,
    Layout,
    Navigation,
}

/// <summary>Lists a routable page in the gallery's navigation.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DemoAttribute(string title, DemoCategory category) : Attribute
{
    public string Title { get; } = title;

    public DemoCategory Category { get; } = category;

    public string? Description { get; init; }

    /// <summary>Position within the category; lower comes first, then by title.</summary>
    public int Order { get; init; }
}
