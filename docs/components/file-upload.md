# File upload

Choose or drop files. In a form they post with it and bind to IFormFile; on their own they upload right away with a progress bar.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/file-upload) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/FileUploadDemo.razor)

## Upload right away

Standalone with OnUpload, files upload as soon as they're chosen or dropped. Type, size and count are checked in the browser first and again on the server. Without JavaScript there's an Upload button.

```razor
<div class="demo-stack">
    <EFileUpload TValue="IReadOnlyList<IFormFile>" Name="photos" Label="Photos" Accept="image/*" Multiple MaxFiles="5"
                 MaxFileSize="5 * 1024 * 1024" OnUpload="ShowUploaded" Hint="Up to five images, 5 MB each." />
    <EFileUpload TValue="IFormFile" Name="notes" Label="Notes" Accept=".txt,.md" MaxFileSize="64 * 1024" OnUpload="ShowUploaded" />
</div>
```

## In a form

A real file input that posts with the form (EForm is already multipart) and binds IFormFile, or a list of them with Multiple. Remove a file before submitting with its ✕.

```razor
<EForm Model="Application" Name="application" OnValidSubmit="Apply">
    <ETextField @bind-Value="Application.Name" />
    <EFileUpload @bind-Value="Application.Resume" Accept=".pdf,.docx,.txt" MaxFileSize="2 * 1024 * 1024"
                 Hint="PDF, Word or text, up to 2 MB." />
    <EFileUpload @bind-Value="Application.Samples" Label="Work samples" Multiple MaxFiles="3" />
    <EButton Type="ButtonType.Submit">Apply</EButton>
</EForm>
```

## Disabled

```razor
<EFileUpload TValue="IFormFile" Name="locked" Label="Locked" Disabled />
```

## EFileUpload parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Accept` | `string` |  | Allowed file types, as in the input's accept attribute: extensions (.pdf), MIME types or wildcards (image/*). |
| `Classes` | `FileUploadClasses` |  | Classes added to the theme's for this instance. |
| `MaxFileSize` | `Int64?` |  | The largest file accepted, in bytes. |
| `MaxFiles` | `int?` |  | How many files can be chosen at once, when Multiple. |
| `Multiple` | `bool` |  | Allows choosing several files. Bind to IReadOnlyList&lt;IFormFile>. |
| `OnUpload` | `EventCallback<FileUpload>` |  | For a field outside a form: uploads the files as soon as they're chosen, with a progress bar. Without JavaScript, the field gets an Upload button instead. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<IFormFile>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `IFormFile` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<IFormFile>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<IFormFile>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
