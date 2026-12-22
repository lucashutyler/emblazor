using System.Reflection;
using System.Text.Json;

namespace Emblazor.Tests;

public sealed class ThemeTests
{
    private static IEnumerable<PropertyInfo> SlotRecords() =>
        typeof(EmblazorTheme).GetProperties().Where(p => p.PropertyType.Name.EndsWith("Classes", StringComparison.Ordinal));

    public static TheoryData<string> ThemeNames() => [.. EmblazorThemes.All.Select(t => t.Name)];

    // Slots a theme leaves without a class on purpose, because the element needs none there. A slot that is new, or that
    // loses its class, fails the test until it's filled in or listed here.
    private static readonly Dictionary<string, string> Unstyled = new()
    {
        ["default"] =
            "Grid.ToolbarButton Menu.Spinner Spinner.Medium",
        ["bootstrap"] =
            "Accordion.Title Alert.Description AppShell.Body AppShell.Content Autocomplete.Listbox " +
            "Breadcrumbs.Label Button.Medium Card.Actions Chart.Canvas Chart.Svg Chart.Line Chart.Area Chip.Label " +
            "Form.Root Grid.Head Grid.HeaderRow Grid.FilterRow Grid.Body Grid.Row Grid.Cell Grid.EditableCell " +
            "Grid.SelectCell Grid.ResizeHandle Menu.Trigger NavMenu.Group Progress.Root " +
            "Grid.ToolbarButton Grid.ActionButton Menu.Spinner Spinner.Medium Stepper.Panel Switch.Track Tooltip.Root TreeView.Item TreeView.Branch",
        ["tailwind"] =
            "Accordion.Item AppShell.Body AppShell.Content Breadcrumbs.Root Chart.Canvas Chart.Svg Chart.Line " +
            "Chart.Area Menu.Trigger NavMenu.Item NavMenu.Group Pagination.Root Pagination.Item " +
            "Grid.ToolbarButton Menu.Spinner Tooltip.Root TreeView.Branch",
        ["shadcn"] =
            "Accordion.Title Alert.Info Alert.Success Alert.Warning AppShell.Body AppShell.Content " +
            "Grid.ToolbarButton Menu.Spinner Breadcrumbs.Root Chart.Canvas Chart.Svg Chart.Line Chart.Area Menu.Trigger NavMenu.Group " +
            "Pagination.Item Toast.Info Toast.Success Toast.Warning Tooltip.Root " +
            "TreeView.Branch",
    };

    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void Every_built_in_theme_fills_every_slot(string themeName)
    {
        var theme = EmblazorThemes.All.Single(t => t.Name == themeName);
        var missing =
            from record in SlotRecords()
            let classes = record.GetValue(theme)
            from slot in record.PropertyType.GetProperties().Where(p => p.PropertyType == typeof(string))
            where string.IsNullOrWhiteSpace((string?)slot.GetValue(classes) ?? Shared(theme, record, slot.Name))
            select $"{record.Name}.{slot.Name}";

        var expected = Unstyled[themeName].Split(' ').ToHashSet(StringComparer.Ordinal);
        var actual = missing.ToHashSet(StringComparer.Ordinal);
        Assert.Equal(("", ""), (string.Join(' ', actual.Except(expected)), string.Join(' ', expected.Except(actual))));
    }

    private static readonly string[] Fields =
        ["TextField", "NumericField", "DateField", "Select", "Checkbox", "Switch", "RadioGroup", "Autocomplete", "FileUpload"];

    /// <summary>What a field falls back to when its own record leaves a slot unset.</summary>
    private static string? Shared(EmblazorTheme theme, PropertyInfo record, string slot)
    {
        if (!Fields.Contains(record.Name))
        {
            return null;
        }

        var shared = record.Name == "Select" && slot == "Input" ? "Select" : slot;
        return (string?)typeof(FieldClasses).GetProperty(shared)?.GetValue(theme.Field);
    }

    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void Slot_classes_reach_parts_through_slots_not_internal_hooks(string themeName)
    {
        var theme = EmblazorThemes.All.Single(t => t.Name == themeName);

        var reaching =
            from text in Strings(JsonSerializer.SerializeToElement(theme with { Name = "", Stylesheet = null }))
            from cls in text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            where cls.Contains("data-e-", StringComparison.Ordinal) || cls.Contains("data-[e-", StringComparison.Ordinal)
            select cls;

        Assert.Equal("", string.Join(' ', reaching.Distinct()));
    }

    [Fact]
    public void Default_theme_slots_use_only_emblazor_classes()
    {
        var foreign =
            from record in SlotRecords()
            let classes = record.GetValue(EmblazorThemes.Default)
            from slot in record.PropertyType.GetProperties().Where(p => p.PropertyType == typeof(string))
            from cls in ((string?)slot.GetValue(classes) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            where !cls.StartsWith("e-", StringComparison.Ordinal)
            select $"{record.Name}.{slot.Name}: {cls}";

        Assert.Empty(foreign);
    }

    // Serializes the themes instead of walking their slot properties as the generator does, so that a slot of a
    // shape the generator doesn't look at still has to be in the manifest.
    [Fact]
    public void The_tailwind_manifest_lists_every_tailwind_and_shadcn_class()
    {
        var manifest = File.ReadAllLines(Path.Combine(RepositoryRoot(), "src", "Emblazor", "wwwroot", "emblazor-tailwind.txt")).ToHashSet(StringComparer.Ordinal);
        var used =
            from theme in new[] { EmblazorThemes.Tailwind, EmblazorThemes.Shadcn }
            from text in Strings(JsonSerializer.SerializeToElement(theme with { Name = "", Stylesheet = null }))
            from cls in text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            select cls;

        Assert.Empty(used.Where(cls => !manifest.Contains(cls)).Distinct());
    }

    private static IEnumerable<string> Strings(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => [element.GetString()!],
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Strings(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Strings),
        _ => [],
    };

    [Fact]
    public void Instance_classes_are_added_to_the_theme_classes()
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var button = context.Render<EButton>(p => p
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
        using var context = new EmblazorTestContext();

        var rendered = context.Render<EThemeProvider>(p => p
            .Add(t => t.Theme, EmblazorThemes.Bootstrap)
            .AddChildContent<EButton>(b => b.AddChildContent("Go")));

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
