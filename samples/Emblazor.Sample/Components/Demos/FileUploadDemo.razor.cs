using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;

namespace Emblazor.Sample.Components.Demos;

public partial class FileUploadDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private ApplicationInput Application { get; } = new();

    private void ShowUploaded(FileUpload upload) =>
        Toasts.Success(string.Join(", ", upload.Files.Select(f => $"{f.FileName} ({Size(f.Length)})")), "Uploaded");

    private void Apply(FormSubmission submission)
    {
        var samples = Application.Samples ?? [];
        Toasts.Success($"{Application.Name} applied with {Application.Resume!.FileName} ({Size(Application.Resume.Length)}) and {samples.Count} work samples.");
    }

    private static string Size(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / (1024.0 * 1024):0.#} MB",
    };

    public sealed class ApplicationInput
    {
        [Required, StringLength(60)]
        public string? Name { get; set; }

        [Required, Display(Name = "Résumé")]
        public IFormFile? Resume { get; set; }

        public IReadOnlyList<IFormFile>? Samples { get; set; }
    }
}
