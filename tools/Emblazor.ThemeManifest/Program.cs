using System.Reflection;
using System.Text;

// Writes every class used by the Tailwind and Shadcn themes to the manifest consumers reference with @source.
// Reflects over the built assembly, so the manifest is generated from the theme definitions themselves.

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: Emblazor.ThemeManifest <Emblazor.dll> <output.txt>");
    return 1;
}

var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
var themes = assembly.GetType("Emblazor.EmblazorThemes", throwOnError: true)!;
var classes = new SortedSet<string>(StringComparer.Ordinal);

foreach (var themeName in new[] { "Tailwind", "Shadcn" })
{
    var theme = themes.GetProperty(themeName, BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
    foreach (var slots in theme.GetType().GetProperties().Where(p => p.PropertyType != typeof(string) && p.Name is not ("EqualityContract" or "Stylesheets")))
    {
        Collect(slots, theme);
    }
}

var content = string.Join('\n', classes) + "\n";
var output = Path.GetFullPath(args[1]);
if (File.Exists(output) && File.ReadAllText(output) == content)
{
    return 0;
}

Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
Console.WriteLine($"Emblazor: wrote {classes.Count} classes to {output}");
return 0;

// Fails the build on a slot shape it doesn't know, so that no class can be left out of the manifest unnoticed.
void Collect(PropertyInfo property, object owner)
{
    var isString = property.PropertyType == typeof(string);
    if (!isString && !property.PropertyType.Name.EndsWith("Classes", StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"{property.DeclaringType!.Name}.{property.Name} is neither a class string nor a *Classes record.");
    }

    var value = property.GetValue(owner);
    if (value is string names)
    {
        classes.UnionWith(names.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
    else if (value is not null)
    {
        foreach (var slot in value.GetType().GetProperties())
        {
            Collect(slot, value);
        }
    }
}
