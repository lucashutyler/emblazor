using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace KindlingUI.Documents;

internal static partial class DocumentJson
{
    /// <summary>
    /// Strict on purpose: posted operations and stored documents are parsed with it, and a property this version
    /// doesn't know means the two sides disagree about what the change does.
    /// </summary>
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowOutOfOrderMetadataProperties = true,
        NumberHandling = JsonNumberHandling.Strict,
        MaxDepth = 32,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    public static bool IsId(string? id) => id is not null && Id().IsMatch(id);

    public static bool IsColor(string color) => Color().IsMatch(color);

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,40}\z")]
    private static partial Regex Id();

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex Color();
}

/// <summary>A posted field or change set that the component's own client wouldn't have sent.</summary>
internal sealed class BadRequestException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>A stored document that can't be read.</summary>
public sealed class DocumentFormatException : Exception
{
    public DocumentFormatException(string message)
        : base(message)
    {
    }

    public DocumentFormatException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
