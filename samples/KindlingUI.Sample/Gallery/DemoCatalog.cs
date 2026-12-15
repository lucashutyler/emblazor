using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace KindlingUI.Sample.Gallery;

public sealed record DemoEntry(Type Page, string Route, DemoAttribute Demo);

/// <summary>Every demo page in the sample, found by its [Demo] attribute.</summary>
public static class DemoCatalog
{
    /// <summary>The page with every component on it, where "Components" links lead.</summary>
    public const string KitchenSinkRoute = "/components";

    public static IReadOnlyList<DemoEntry> All { get; } = typeof(DemoCatalog).Assembly.GetTypes()
        .Select(type => (type, route: type.GetCustomAttribute<RouteAttribute>(), demo: type.GetCustomAttribute<DemoAttribute>()))
        .Where(t => t.route is not null && t.demo is not null)
        .Select(t => new DemoEntry(t.type, t.route!.Template, t.demo!))
        .OrderBy(e => e.Demo.Category).ThenBy(e => e.Demo.Order).ThenBy(e => e.Demo.Title, StringComparer.Ordinal)
        .ToList();

    public static DemoEntry? For(Type page) => All.FirstOrDefault(e => e.Page == page);
}
