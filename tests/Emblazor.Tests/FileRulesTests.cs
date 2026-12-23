using Microsoft.AspNetCore.Http;

namespace Emblazor.Tests;

public sealed class FileRulesTests
{
    private static FormFile File(string name, string contentType, long length = 10) =>
        new(Stream.Null, 0, length, "file", name) { Headers = new HeaderDictionary(), ContentType = contentType };

    [Theory]
    [InlineData(".pdf", "report.PDF", "application/octet-stream", true)]
    [InlineData(".pdf,.docx", "letter.docx", "", true)]
    [InlineData(".pdf", "report.pdf.exe", "application/pdf", false)]
    [InlineData("image/*", "photo.heic", "image/heic", true)]
    [InlineData("image/*", "notes.txt", "text/plain", false)]
    [InlineData("text/plain", "notes.txt", "text/plain; charset=utf-8", true)]
    [InlineData(" .txt , text/csv ", "data.csv", "text/csv", true)]
    [InlineData("", "anything.bin", "", true)]
    public void Accept_matches_extensions_mime_types_and_wildcards(string accept, string fileName, string contentType, bool accepted) =>
        Assert.Equal(accepted, FileRules.Accepts(accept, File(fileName, contentType)));

    [Fact]
    public void Every_broken_rule_is_reported()
    {
        var strings = new EmblazorStrings();
        var files = new[] { File("a.txt", "text/plain", 5000), File("b.exe", "application/octet-stream"), File("c.txt", "text/plain") };

        var errors = FileRules.Check(files, ".txt", 1024, 2, strings);

        Assert.Equal(["Too many files. The limit is 2.", "a.txt is larger than 1 KB.", "b.exe isn't an accepted file type."], errors);
    }

    [Theory]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(5 * 1024 * 1024, "5 MB")]
    public void Sizes_are_shown_in_binary_units(long bytes, string expected) =>
        Assert.Equal(expected, FileRules.FormatSize(bytes, new()));
}
