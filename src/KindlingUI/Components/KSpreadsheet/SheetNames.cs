namespace KindlingUI;

internal static class SheetNames
{
    /// <summary>A, B, … Z, AA, AB, …</summary>
    public static string Column(int index)
    {
        var name = "";
        for (var i = index + 1; i > 0; i = (i - 1) / 26)
        {
            name = (char)('A' + ((i - 1) % 26)) + name;
        }

        return name;
    }

    public static string? Align(SheetCell? cell) => cell switch
    {
        null => null,
        { Format.Align: { } align } => align.ToString().ToLowerInvariant(),
        { Error: null, Value: double } => "right",
        { Error: not null } or { Value: bool } => "center",
        _ => null,
    };
}
