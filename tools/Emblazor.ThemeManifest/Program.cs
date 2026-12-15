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
    foreach (var slots in theme.GetType().GetProperties().Where(p => p.PropertyType.Name.EndsWith("Classes", StringComparison.Ordinal)))
    {
        var record = slots.GetValue(theme);
        if (record is null)
        {
            continue;
        }

        foreach (var slot in record.GetType().GetProperties().Where(p => p.PropertyType == typeof(string)))
        {
            if (slot.GetValue(record) is string value)
            {
                classes.UnionWith(value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
        }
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
