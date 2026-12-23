using System.Globalization;
using System.Text;

namespace Emblazor.Rendering;

/// <summary>
/// Numbers the ids of one part of a page that a response can return on its own, such as a grid row. A response that
/// renders only that part would otherwise count from the start again and repeat ids elsewhere on the page. Named
/// for what it holds, a part gets the same ids however it's rendered.
/// </summary>
internal sealed class IdScope(string name)
{
    private int _next;

    public string Next(string prefix) => $"{prefix}-{name}-{++_next}";

    /// <summary>A scope name for one item's content. Keys can hold spaces, which would split an ARIA id list.</summary>
    public static string For(string container, string key)
    {
        var name = new StringBuilder(container).Append('.');
        foreach (var character in key)
        {
            if (char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
            {
                name.Append(character);
            }
            else
            {
                name.Append(CultureInfo.InvariantCulture, $".{(int)character:x4}");
            }
        }

        return name.ToString();
    }
}
