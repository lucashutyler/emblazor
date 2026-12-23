using Emblazor.Actions;
using Emblazor.Forms;
using Emblazor.Theming;

namespace Emblazor;

/// <summary>
/// Choose or drop files. Inside an <see cref="EForm"/> it's a file input that posts with the form and binds
/// <see cref="IFormFile"/>, or <see cref="IReadOnlyList{T}"/> of <see cref="IFormFile"/> when
/// <see cref="Multiple"/>. Standalone with <see cref="OnUpload"/>, it uploads as soon as files are chosen and
/// shows the progress. Size, count and type limits are checked in the browser and again on the server.
/// </summary>
/// <remarks>
/// Standalone, nothing binds to infer the value type from, so set it: <c>TValue="IFormFile"</c>.
/// Without JavaScript it's a plain file input, with an Upload button when standalone.
/// </remarks>
public partial class EFileUpload<TValue>
{
    private static readonly bool BindsList =
        typeof(TValue) != typeof(IFormFile) && typeof(TValue) != typeof(object) && typeof(TValue).IsAssignableFrom(typeof(IFormFile[]));

    private IReadOnlyList<string> _uploadErrors = [];

    /// <summary>Allowed file types, as in the input's accept attribute: extensions (<c>.pdf</c>), MIME types or wildcards (<c>image/*</c>).</summary>
    [Parameter] public string? Accept { get; set; }

    /// <summary>Allows choosing several files. Bind to <c>IReadOnlyList&lt;IFormFile&gt;</c>.</summary>
    [Parameter] public bool Multiple { get; set; }

    /// <summary>The largest file accepted, in bytes.</summary>
    [Parameter] public long? MaxFileSize { get; set; }

    /// <summary>How many files can be chosen at once, when <see cref="Multiple"/>.</summary>
    [Parameter] public int? MaxFiles { get; set; }

    /// <summary>
    /// For a field outside a form: uploads the files as soon as they're chosen, with a progress bar. Without
    /// JavaScript, the field gets an Upload button instead.
    /// </summary>
    [Parameter] public EventCallback<FileUpload> OnUpload { get; set; }

    /// <summary>Classes added to the theme's for this instance.</summary>
    [Parameter] public FileUploadClasses? Classes { get; set; }

    private protected override string ComponentName => "EFileUpload";

    private bool HasUpload => OnUpload.HasDelegate;

    private string UploadFormName => InputFormName.For("efileupload", InputName);

    private string? UploadFormId => HasUpload ? ActionForm.IdFor(UploadFormName) : null;

    private int FileLimit => Multiple ? MaxFiles ?? int.MaxValue : 1;

    private IReadOnlyList<string> FieldErrors => _uploadErrors.Count > 0 ? _uploadErrors : Errors;

    private string? UploadButtonClass => Css.Join(Theme.Button.Root, Theme.Button.Secondary, Theme.Button.Small);

    protected override void OnParametersSet()
    {
        if (typeof(TValue) != typeof(IFormFile) && !BindsList)
        {
            throw new InvalidOperationException($"An EFileUpload binds IFormFile, or IReadOnlyList<IFormFile> when Multiple, not {typeof(TValue).Name}.");
        }

        if (Multiple && !BindsList)
        {
            throw new InvalidOperationException("An EFileUpload with Multiple binds IReadOnlyList<IFormFile>.");
        }

        if (OnChange.HasDelegate)
        {
            throw new InvalidOperationException("An EFileUpload uploads through OnUpload, not OnChange.");
        }

        if (HasUpload && InForm)
        {
            throw new InvalidOperationException("OnUpload is for an EFileUpload outside a form. Inside an EForm the files post with the form and bind to the model.");
        }

        if (MaxFileSize <= 0 || MaxFiles <= 0)
        {
            throw new ArgumentException("MaxFileSize and MaxFiles must be positive.");
        }

        base.OnParametersSet();

        if (HasUpload && InputName is null)
        {
            throw new InvalidOperationException("An EFileUpload with OnUpload needs a Name so its files can be posted.");
        }
    }

    private protected override bool TryParsePosted(IFormCollection form, out TValue? value, out string? error)
    {
        var files = FileRules.Posted(form, InputName!);
        var errors = FileRules.Check(files, Accept, MaxFileSize, FileLimit, Strings);
        if (errors.Count > 0)
        {
            value = default;
            error = string.Join(" ", errors);
            return false;
        }

        value = files.Count == 0 ? default : BindsList ? (TValue)(object)files : (TValue)files[0];
        error = null;
        return true;
    }

    private async Task HandleUploadAsync(EmblazorAction action)
    {
        if (Disabled)
        {
            RefuseDisabled();
            return;
        }

        var files = FileRules.Posted(action.Form, InputName!);
        IReadOnlyList<string> errors = files.Count == 0
            ? [Strings.Required]
            : FileRules.Check(files, Accept, MaxFileSize, FileLimit, Strings);
        if (errors.Count == 0)
        {
            var upload = new FileUpload(InputName!, files);
            await OnUpload.InvokeAsync(upload);
            errors = upload.Errors;
        }

        _uploadErrors = errors;
        PageRequest.SetResult(errors.Count > 0
            ? ActionResponse.Invalid(new Dictionary<string, string[]> { [InputName!] = [.. errors] })
            : ActionResponse.Success());
    }
}
