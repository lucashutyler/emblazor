namespace KindlingUI;

/// <summary>Application-wide KindlingUI settings, configured through <c>AddKindlingUI(options => ...)</c>.</summary>
public sealed class KindlingOptions
{
    /// <summary>The theme every component uses unless a <see cref="KThemeProvider"/> overrides it.</summary>
    public KindlingTheme Theme { get; set; } = KindlingThemes.Default;

    /// <summary>Built-in text shown by components, for localization.</summary>
    public KindlingStrings Strings { get; set; } = new();
}
