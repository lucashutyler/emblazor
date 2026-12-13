using System.Reflection;

namespace KindlingUI.Tests;

public sealed class ThemeTests
{
    private static IEnumerable<PropertyInfo> SlotRecords() =>
        typeof(KindlingTheme).GetProperties().Where(p => p.PropertyType.Name.EndsWith("Classes", StringComparison.Ordinal));

    public static TheoryData<string> ThemeNames() => [.. KindlingThemes.All.Select(t => t.Name)];

    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void Every_built_in_theme_fills_every_slot(string themeName)
    {
        var theme = KindlingThemes.All.Single(t => t.Name == themeName);
        var missing =
            from record in SlotRecords()
            let classes = record.GetValue(theme)
            from slot in record.PropertyType.GetProperties().Where(p => p.PropertyType == typeof(string))
            where slot.GetValue(classes) is null
            select $"{record.Name}.{slot.Name}";

        Assert.Empty(missing);
    }

    [Fact]
    public void Default_theme_slots_use_only_kindling_classes()
    {
        var foreign =
            from record in SlotRecords()
            let classes = record.GetValue(KindlingThemes.Default)
            from slot in record.PropertyType.GetProperties().Where(p => p.PropertyType == typeof(string))
            from cls in ((string?)slot.GetValue(classes) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            where !cls.StartsWith("k-", StringComparison.Ordinal)
            select $"{record.Name}.{slot.Name}: {cls}";

        Assert.Empty(foreign);
    }

    [Fact]
    public void The_tailwind_manifest_lists_every_tailwind_and_shadcn_class()
    {
        var manifest = File.ReadAllLines(Path.Combine(RepositoryRoot(), "src", "KindlingUI", "wwwroot", "kindling-tailwind.txt")).ToHashSet(StringComparer.Ordinal);
        var used =
            from theme in new[] { KindlingThemes.Tailwind, KindlingThemes.Shadcn }
            from record in SlotRecords()
            let classes = record.GetValue(theme)
            from slot in record.PropertyType.GetProperties().Where(p => p.PropertyType == typeof(string))
            from cls in ((string?)slot.GetValue(classes) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            select cls;

        Assert.Empty(used.Where(cls => !manifest.Contains(cls)).Distinct());
    }

    [Fact]
    public void Instance_classes_are_added_to_the_theme_classes()
    {
        using var context = new KindlingTestContext(KindlingThemes.Bootstrap);

        var button = context.Render<KButton>(p => p
            .Add(b => b.Class, "w-100")
            .Add(b => b.Classes, new ButtonClasses { Root = "shadow" })
            .AddChildContent("Go"));

        var classes = button.Find("button").ClassList;
        Assert.Contains("btn", classes);
        Assert.Contains("shadow", classes);
        Assert.Contains("w-100", classes);
    }

    [Fact]
    public void A_theme_provider_overrides_the_theme_for_its_children()
    {
        using var context = new KindlingTestContext();

        var rendered = context.Render<KThemeProvider>(p => p
            .Add(t => t.Theme, KindlingThemes.Bootstrap)
            .AddChildContent<KButton>(b => b.AddChildContent("Go")));

        Assert.Contains("btn", rendered.Find("button").ClassList);
    }

    internal static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Couldn't find the repository root.");
    }
}
