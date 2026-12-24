using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Gallery;

public sealed record ApiParameter(string Name, string Type, string? Default, string? Summary, bool Required);

/// <summary>A component's parameters with their XML doc summaries, read from Emblazor.xml.</summary>
public static partial class ApiDocs
{
    private static readonly Lazy<Dictionary<string, string>> Summaries = new(LoadSummaries);
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<ApiParameter>> Cache = new();

    public static IReadOnlyList<ApiParameter> For(Type component) => Cache.GetOrAdd(component, static type =>
    {
        var instance = type.IsAbstract || type.ContainsGenericParameters ? null : Activator.CreateInstance(type);
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<ParameterAttribute>() is { CaptureUnmatchedValues: false })
            .OrderBy(p => p.GetCustomAttribute<EditorRequiredAttribute>() is null)
            .ThenBy(p => p.DeclaringType == type ? 0 : 1)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => new ApiParameter(
                p.Name,
                FriendlyName(p.PropertyType),
                DefaultOf(p, instance),
                SummaryOf(p),
                p.GetCustomAttribute<EditorRequiredAttribute>() is not null))
            .ToList();
    });

    public static string FriendlyName(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return FriendlyName(underlying) + "?";
        }

        if (!type.IsGenericType)
        {
            return type.Name switch
            {
                "String" => "string",
                "Boolean" => "bool",
                "Int32" => "int",
                "Int64" => "long",
                "Object" => "object",
                "Decimal" => "decimal",
                "Double" => "double",
                _ => type.Name,
            };
        }

        var name = type.Name[..type.Name.IndexOf('`')];
        return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(FriendlyName))}>";
    }

    private static string? DefaultOf(PropertyInfo property, object? instance)
    {
        if (instance is null || property.GetIndexParameters().Length > 0)
        {
            return null;
        }

        return property.GetValue(instance) switch
        {
            null => null,
            bool b => b ? "true" : null,
            string s when s.Length > 0 => $"\"{s}\"",
            Enum e => $"{e.GetType().Name}.{e}",
            int i when i != 0 => i.ToString(System.Globalization.CultureInfo.InvariantCulture),
            long l when l != 0 => l.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private static string? SummaryOf(PropertyInfo property)
    {
        var declaring = property.DeclaringType!;
        var typeName = (declaring.IsGenericType ? declaring.GetGenericTypeDefinition() : declaring).FullName;
        return Summaries.Value.GetValueOrDefault($"P:{typeName}.{property.Name}");
    }

    private static Dictionary<string, string> LoadSummaries()
    {
        var path = Path.ChangeExtension(typeof(EButton).Assembly.Location, ".xml");
        if (!System.IO.File.Exists(path))
        {
            return [];
        }

        return XDocument.Load(path).Descendants("member")
            .Where(m => m.Element("summary") is not null)
            .ToDictionary(m => (string)m.Attribute("name")!, m => Whitespace().Replace(Flatten(m.Element("summary")!), " ").Trim());
    }

    private static string Flatten(XElement element) => string.Concat(element.Nodes().Select(node => node switch
    {
        XText text => text.Value,
        XElement { Name.LocalName: "see" } see => ((string?)see.Attribute("cref"))?.Split('(')[0].Split('.', ':').Last().Split('{', '`')[0] ?? (string?)see.Attribute("langword") ?? "",
        XElement { Name.LocalName: "paramref" or "typeparamref" } reference => (string?)reference.Attribute("name") ?? "",
        XElement child => Flatten(child),
        _ => "",
    }));

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
