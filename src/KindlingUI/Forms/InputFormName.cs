namespace KindlingUI.Forms;

/// <summary>
/// Names the action form a field posts its own actions through. Derived from the input name, so it's stable
/// across requests; a collision on one page fails like any other duplicate form name.
/// </summary>
internal static class InputFormName
{
    public static string For(string prefix, string? inputName) =>
        inputName is null ? prefix : $"{prefix}-{string.Concat(inputName.Select(SafeChar))}";

    private static char SafeChar(char c) => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '-';
}
