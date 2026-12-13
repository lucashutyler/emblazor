namespace KindlingUI.Theming;

internal static class Css
{
    /// <summary>Joins class lists, skipping empty ones. Returns null when nothing remains, so Razor omits the attribute.</summary>
    public static string? Join(params ReadOnlySpan<string?> parts)
    {
        string? single = null;
        var count = 0;
        foreach (var part in parts)
        {
            if (!string.IsNullOrWhiteSpace(part))
            {
                single = part;
                count++;
            }
        }

        if (count <= 1)
        {
            return single?.Trim();
        }

        var joined = new List<string>(count);
        foreach (var part in parts)
        {
            if (!string.IsNullOrWhiteSpace(part))
            {
                joined.Add(part.Trim());
            }
        }

        return string.Join(' ', joined);
    }
}
