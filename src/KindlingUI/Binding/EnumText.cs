using System.Collections.Concurrent;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text;

namespace KindlingUI.Binding;

/// <summary>Display text for enum values: [Display(Name)], then [Description], then the name split into words.</summary>
internal static class EnumText
{
    private static readonly ConcurrentDictionary<Enum, string> Cache = new();

    public static string Display(Enum value) => Cache.GetOrAdd(value, static v =>
    {
        var member = v.GetType().GetField(v.ToString(), BindingFlags.Public | BindingFlags.Static);
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName()
            ?? member?.GetCustomAttribute<DescriptionAttribute>()?.Description
            ?? Words(v.ToString());
    });

    public static IEnumerable<(string Value, string Text)> Options(Type enumType) =>
        Enum.GetValues(enumType).Cast<Enum>().Select(e => (e.ToString(), Display(e)));

    public static string Words(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                builder.Append(' ');
            }

            builder.Append(name[i]);
        }

        return builder.ToString();
    }
}
