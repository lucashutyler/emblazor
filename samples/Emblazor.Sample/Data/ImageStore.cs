using System.Collections.Concurrent;

namespace Emblazor.Sample.Data;

/// <summary>Where the sample keeps the images added to its documents: the newest few, in memory.</summary>
public sealed class ImageStore
{
    private const int MaxImages = 50;

    private static readonly (string Type, byte[] Start)[] Signatures =
    [
        ("image/png", [0x89, 0x50, 0x4E, 0x47]),
        ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        ("image/gif", "GIF8"u8.ToArray()),
        ("image/webp", "RIFF"u8.ToArray()),
    ];

    private readonly ConcurrentDictionary<string, (string Type, byte[] Content)> _images = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _order = new();

    public static void MapEndpoint(IEndpointRouteBuilder app) => app.MapGet("/images/{id}", (string id, ImageStore store, HttpContext context) =>
    {
        context.Response.Headers.XContentTypeOptions = "nosniff";
        return store._images.TryGetValue(id, out var image) ? Results.Bytes(image.Content, image.Type) : Results.NotFound();
    });

    /// <summary>Stores an image and accepts it, or rejects it when its content isn't one, whatever its name and type say.</summary>
    public async Task ReceiveAsync(ImageUpload upload)
    {
        using var content = new MemoryStream();
        await upload.File.CopyToAsync(content);
        var bytes = content.ToArray();
        if (Array.Find(Signatures, s => bytes.AsSpan().StartsWith(s.Start)).Type is not { } type)
        {
            upload.Reject("That file isn't a PNG, JPEG, GIF or WebP image.");
            return;
        }

        upload.Accept(Add(type, bytes));
    }

    /// <summary>Keeps an image, and returns the address it is served at.</summary>
    public string Add(string type, byte[] content)
    {
        var id = Guid.NewGuid().ToString("N");
        _images[id] = (type, content);
        _order.Enqueue(id);
        if (_order.Count > MaxImages && _order.TryDequeue(out var oldest))
        {
            _images.TryRemove(oldest, out _);
        }

        return $"/images/{id}";
    }
}
