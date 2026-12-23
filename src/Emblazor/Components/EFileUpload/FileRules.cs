using System.Globalization;

namespace Emblazor;

/// <summary>
/// The server-side checks of an upload: the same rules the browser applies before posting, repeated because
/// posted files are untrusted. A file's type comes from the client, so it's a convenience, not a security check.
/// </summary>
internal static class FileRules
{
    /// <summary>The files posted under <paramref name="name"/>, without the empty part a file input posts when nothing was chosen.</summary>
    public static IReadOnlyList<IFormFile> Posted(IFormCollection form, string name) =>
        form.Files.GetFiles(name).Where(f => !string.IsNullOrEmpty(f.FileName)).ToArray();

    public static List<string> Check(IReadOnlyList<IFormFile> files, string? accept, long? maxFileSize, int maxFiles, EmblazorStrings strings)
    {
        var errors = new List<string>();
        if (files.Count > maxFiles)
        {
            errors.Add(string.Format(CultureInfo.CurrentCulture, strings.TooManyFiles, maxFiles));
        }

        foreach (var file in files)
        {
            if (!Accepts(accept, file))
            {
                errors.Add(string.Format(CultureInfo.CurrentCulture, strings.FileTypeNotAllowed, file.FileName));
            }
            else if (maxFileSize is { } max && file.Length > max)
            {
                errors.Add(string.Format(CultureInfo.CurrentCulture, strings.FileTooLarge, file.FileName, FormatSize(max, strings)));
            }
        }

        return errors;
    }

    /// <summary>Matches a file against an <c>accept</c> attribute: extensions (<c>.pdf</c>), MIME types and wildcards (<c>image/*</c>).</summary>
    public static bool Accepts(string? accept, IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(accept))
        {
            return true;
        }

        var contentType = (file.ContentType ?? "").Split(';')[0].Trim();
        return accept.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(token => Matches(token, file.FileName, contentType));
    }

    private static bool Matches(string token, string fileName, string contentType)
    {
        if (token.StartsWith('.'))
        {
            return fileName.EndsWith(token, StringComparison.OrdinalIgnoreCase);
        }

        if (token.EndsWith("/*", StringComparison.Ordinal))
        {
            return contentType.StartsWith(token[..^1], StringComparison.OrdinalIgnoreCase);
        }

        return contentType.Equals(token, StringComparison.OrdinalIgnoreCase);
    }

    public static string FormatSize(long bytes, EmblazorStrings strings)
    {
        string[] units = [strings.Bytes, strings.Kilobytes, strings.Megabytes, strings.Gigabytes, strings.Terabytes];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return string.Format(CultureInfo.CurrentCulture, units[unit], size.ToString(unit == 0 ? "0" : "0.#", CultureInfo.CurrentCulture));
    }
}
