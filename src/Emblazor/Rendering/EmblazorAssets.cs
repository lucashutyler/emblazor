using System.Globalization;
using System.Text.Json;
using Emblazor.Actions;
using Emblazor.Theming;
using Microsoft.Extensions.Options;

namespace Emblazor.Rendering;

/// <summary>
/// Emitted by every component. The first one on a page links the stylesheets and
/// runtime (so consumers add no tags), the themed templates the runtime clones for toasts and confirmations,
/// and the toast region, including toasts carried across a redirect. These take that first component's theme;
/// a later one only links the stylesheets of a theme not seen yet. All of it is phrasing content outside the
/// templates, so that a component inside a paragraph doesn't end it.
/// </summary>
internal sealed class EmblazorAssets : EmblazorComponentBase, IDisposable
{
    internal const string CoreStylesheet = "_content/Emblazor/emblazor.css";
    internal const string Script = "_content/Emblazor/emblazor.js";

    private bool _owner;
    private IReadOnlyList<string> _stylesheets = [];
    private IReadOnlyList<EmblazorToast> _carried = [];

    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    [Inject] private IOptions<EmblazorOptions> Options { get; set; } = default!;

    [CascadingParameter] private HttpContext? HttpContext { get; set; }

    protected override void OnInitialized()
    {
        if (IsActionRequest || PageRequest.IsRegionQuery)
        {
            return;
        }

        // A subtree under its own EThemeProvider brings stylesheets the first component on the page didn't.
        _stylesheets = [.. Theme.Stylesheets.Where(PageRequest.LinkedStylesheets.Add)];
        if (PageRequest.AssetsRendered)
        {
            return;
        }

        PageRequest.AssetsRendered = true;
        _owner = true;
        Toasts.Changed += OnToastsChanged;

        if (HttpContext is not null)
        {
            _carried = EmblazorToasts.ReadCookie(HttpContext);
            if (_carried.Count > 0)
            {
                EmblazorToasts.DeleteCookie(HttpContext);
            }
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (!_owner)
        {
            BuildStylesheets(builder);
            return;
        }

        builder.OpenElement(0, "link");
        builder.AddAttribute(1, "rel", "stylesheet");
        builder.AddAttribute(2, "href", Assets[CoreStylesheet]);
        builder.AddAttribute(3, "data-e-asset", "core");
        builder.CloseElement();

        builder.OpenRegion(10);
        BuildStylesheets(builder);
        builder.CloseRegion();

        builder.OpenElement(20, "script");
        builder.AddAttribute(21, "type", "module");
        builder.AddAttribute(22, "src", Assets[Script]);
        builder.AddAttribute(23, "data-e-asset", "script");
        builder.CloseElement();

        builder.OpenElement(30, "template");
        builder.AddAttribute(31, "data-e-template", "toast");
        BuildToast(builder, null);
        builder.CloseElement();

        builder.OpenElement(40, "template");
        builder.AddAttribute(41, "data-e-template", "confirm");
        BuildConfirm(builder);
        builder.CloseElement();

        builder.OpenElement(50, "span");
        builder.AddAttribute(51, "class", Theme.Toast.Region);
        builder.AddAttribute(52, "data-e-toasts");
        builder.AddAttribute(53, "role", "region");
        builder.AddAttribute(54, "aria-label", Strings.Notifications);
        builder.AddAttribute(55, "aria-live", "polite");
        builder.AddAttribute(56, "data-e-strings", ClientStrings());
        builder.AddAttribute(57, "data-e-static-preview", Options.Value.StaticPreview);
        builder.AddAttribute(58, "data-e-cookie-path", HttpContext is null ? null : EmblazorToasts.CookiePath(HttpContext));
        foreach (var toast in _carried.Concat(Toasts.Pending))
        {
            BuildToast(builder, toast);
        }

        builder.CloseElement();
    }

    private void BuildStylesheets(RenderTreeBuilder builder)
    {
        foreach (var stylesheet in _stylesheets)
        {
            builder.OpenElement(0, "link");
            builder.AddAttribute(1, "rel", "stylesheet");
            builder.AddAttribute(2, "href", Assets[stylesheet]);
            builder.AddAttribute(3, "data-e-asset", "theme");
            builder.CloseElement();
        }
    }

    private void BuildToast(RenderTreeBuilder builder, EmblazorToast? toast)
    {
        var classes = Theme.Toast;
        builder.OpenRegion(100);
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", Css.Join(classes.Root, toast is null ? null : classes.Level(toast.Level)));
        builder.AddAttribute(2, "role", toast?.Level == EMessageLevel.Error ? "alert" : "status");
        builder.AddAttribute(3, "data-e-toast");
        builder.AddAttribute(4, "data-level", toast?.Level.ToString().ToLowerInvariant());
        builder.AddAttribute(5, "data-e-level-classes", JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            ["info"] = classes.Info,
            ["success"] = classes.Success,
            ["warning"] = classes.Warning,
            ["error"] = classes.Error,
        }));

        builder.OpenElement(10, "span");
        builder.AddAttribute(11, "class", classes.Content);

        builder.OpenElement(20, "span");
        builder.AddAttribute(21, "class", classes.Description);
        builder.OpenElement(22, "strong");
        builder.AddAttribute(23, "class", classes.Title);
        builder.AddAttribute(24, "data-e-slot", "title");
        builder.AddAttribute(25, "hidden", toast?.Title is null);
        builder.AddContent(26, toast?.Title);
        builder.CloseElement();
        builder.OpenElement(27, "span");
        builder.AddAttribute(28, "data-e-slot", "message");
        builder.AddContent(29, toast?.Message);
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(30, "button");
        builder.AddAttribute(31, "type", "button");
        builder.AddAttribute(32, "class", classes.Close);
        builder.AddAttribute(33, "data-e-dismiss");
        builder.AddAttribute(34, "aria-label", Strings.Dismiss);
        builder.OpenElement(35, "span");
        builder.AddAttribute(36, "aria-hidden", "true");
        builder.AddAttribute(37, "data-e-glyph");
        builder.AddContent(38, "✕");
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();
        builder.CloseElement();
        builder.CloseRegion();
    }

    private void BuildConfirm(RenderTreeBuilder builder)
    {
        var dialog = Theme.Dialog;
        builder.OpenRegion(200);
        builder.OpenElement(0, "dialog");
        builder.AddAttribute(1, "class", dialog.Root);
        builder.AddAttribute(2, "data-e-confirm");
        builder.AddAttribute(3, "role", "alertdialog");

        builder.OpenElement(10, "form");
        builder.AddAttribute(11, "method", "dialog");
        builder.AddAttribute(12, "class", dialog.Panel);

        builder.OpenElement(20, "div");
        builder.AddAttribute(21, "class", dialog.Header);
        builder.OpenElement(22, "h2");
        builder.AddAttribute(23, "class", dialog.Title);
        builder.AddAttribute(24, "data-e-slot", "title");
        builder.CloseElement();
        builder.OpenElement(25, "p");
        builder.AddAttribute(26, "class", dialog.Description);
        builder.AddAttribute(27, "data-e-slot", "message");
        builder.CloseElement();
        builder.CloseElement();

        builder.OpenElement(30, "div");
        builder.AddAttribute(31, "class", dialog.Footer);
        builder.OpenElement(32, "button");
        builder.AddAttribute(33, "type", "submit");
        builder.AddAttribute(34, "value", "cancel");
        builder.AddAttribute(35, "class", ButtonClass(ButtonVariant.Outline));
        builder.AddAttribute(36, "data-e-slot", "cancel");
        builder.AddContent(37, Strings.Cancel);
        builder.CloseElement();
        builder.OpenElement(40, "button");
        builder.AddAttribute(41, "type", "submit");
        builder.AddAttribute(42, "value", "confirm");
        builder.AddAttribute(43, "class", ButtonClass(ButtonVariant.Primary));
        builder.AddAttribute(44, "data-e-danger-class", ButtonClass(ButtonVariant.Danger));
        builder.AddAttribute(45, "data-e-slot", "confirm");
        builder.AddContent(47, Strings.Confirm);
        builder.CloseElement();
        builder.CloseElement();

        builder.CloseElement();
        builder.CloseElement();
        builder.CloseRegion();
    }

    private string? ButtonClass(ButtonVariant variant) =>
        Css.Join(Theme.Button.Root, Theme.Button.Variant(variant), Theme.Button.Medium);

    private string ClientStrings() => JsonSerializer.Serialize(new
    {
        networkError = Strings.NetworkError,
        serverError = Strings.ServerError,
        confirm = Strings.Confirm,
        cancel = Strings.Cancel,
        dismiss = Strings.Dismiss,
        yes = Strings.Yes,
        no = Strings.No,
        searching = Strings.Searching,
        noOptions = Strings.NoOptions,
        searchFailed = Strings.SearchFailed,
        loadError = Strings.LoadError,
        fileTooLarge = Strings.FileTooLarge,
        tooManyFiles = Strings.TooManyFiles,
        fileTypeNotAllowed = Strings.FileTypeNotAllowed,
        removeFile = Strings.RemoveFile,
        fileAdded = Strings.FileAdded,
        fileRemoved = Strings.FileRemoved,
        saved = Strings.Saved,
        oneResult = Strings.OneResult,
        resultCount = Strings.ResultCount,
        uploaded = Strings.Uploaded,
        rowRemoved = Strings.RowRemoved,
        itemsLoaded = Strings.ItemsLoaded,
        oneItemLoaded = Strings.OneItemLoaded,
        sizeUnits = new[] { Strings.Bytes, Strings.Kilobytes, Strings.Megabytes, Strings.Gigabytes, Strings.Terabytes },
        required = Strings.Required,
        invalidValue = Strings.InvalidValue,
        minimumValue = Strings.MinimumValue,
        maximumValue = Strings.MaximumValue,
        stepValue = Strings.StepValue,
        earliestValue = Strings.EarliestValue,
        latestValue = Strings.LatestValue,
        tooShort = Strings.TooShort,
        tooLong = Strings.TooLong,
        culture = CultureInfo.CurrentCulture.Name,
        staticPreviewNotSaved = Strings.StaticPreviewNotSaved,
        staticPreviewNeedsServer = Strings.StaticPreviewNeedsServer,
    }, EmblazorActionMiddleware.JsonOptions);

    private void OnToastsChanged() => StateHasChanged();

    public void Dispose() => Toasts.Changed -= OnToastsChanged;
}
