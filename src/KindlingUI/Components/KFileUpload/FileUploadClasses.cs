using KindlingUI.Theming;

namespace KindlingUI;

public sealed record FileUploadClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }

    /// <summary>The area files can be dropped on. Has <c>data-state="dragover"</c> while files are dragged over it.</summary>
    public string? DropZone { get; init; }

    /// <summary>The native file input. With JavaScript it covers the drop zone invisibly, so a click anywhere opens the picker.</summary>
    public string? Input { get; init; }

    /// <summary>The "Choose files or drop them here" text, shown with JavaScript.</summary>
    public string? Prompt { get; init; }
    public string? PromptAction { get; init; }
    public string? List { get; init; }

    /// <summary>A chosen file. Has <c>data-state</c> <c>uploading</c>, <c>uploaded</c> or <c>failed</c> during a standalone upload.</summary>
    public string? Item { get; init; }
    public string? FileName { get; init; }
    public string? FileSize { get; init; }
    public string? Remove { get; init; }
    public string? Progress { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly FileUploadClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Label = FieldLook.Default.Label,
        RequiredMark = FieldLook.Default.RequiredMark,
        DropZone = "k-file-upload__dropzone",
        Input = "k-file-upload__input",
        Prompt = "k-file-upload__prompt",
        PromptAction = "k-file-upload__action",
        List = "k-file-upload__list",
        Item = "k-file-upload__item",
        FileName = "k-file-upload__name",
        FileSize = "k-file-upload__size",
        Remove = "k-file-upload__remove",
        Progress = "k-file-upload__progress",
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly FileUploadClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Label = FieldLook.Bootstrap.Label,
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        DropZone = "k-bs-dropzone rounded-3 p-3 text-center",
        Input = FieldLook.Bootstrap.Input,
        Prompt = "small text-body-secondary",
        PromptAction = "link-primary fw-semibold",
        List = "list-group mt-2",
        Item = "list-group-item d-flex align-items-center gap-2",
        FileName = "text-truncate flex-grow-1",
        FileSize = "small text-body-secondary text-nowrap",
        Remove = "btn-close",
        Progress = "k-bs-progress w-100 mt-2",
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly FileUploadClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Label = FieldLook.Tailwind.Label,
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        DropZone = "flex flex-col items-center justify-center gap-1 rounded-lg border-2 border-dashed border-zinc-300 bg-zinc-50 p-6 text-center transition-colors hover:border-zinc-400 has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-blue-500/30 data-[state=dragover]:border-blue-500 data-[state=dragover]:bg-blue-50 dark:border-zinc-700 dark:bg-zinc-900 dark:data-[state=dragover]:bg-blue-950",
        Input = "block w-full text-sm text-zinc-700 file:mr-3 file:cursor-pointer file:rounded-md file:border-0 file:bg-zinc-200 file:px-3 file:py-1.5 file:text-sm file:font-medium dark:text-zinc-300 dark:file:bg-zinc-800",
        Prompt = "text-sm text-zinc-500 dark:text-zinc-400",
        PromptAction = "font-medium text-blue-600 dark:text-blue-400",
        List = "grid gap-1.5",
        Item = "flex items-center gap-3 rounded-md border border-zinc-200 px-3 py-2 text-sm data-[state=failed]:border-red-300 data-[state=uploading]:opacity-70 dark:border-zinc-800 dark:data-[state=failed]:border-red-900",
        FileName = "min-w-0 flex-1 truncate font-medium",
        FileSize = "shrink-0 text-zinc-500 dark:text-zinc-400",
        Remove = "inline-flex size-6 shrink-0 cursor-pointer items-center justify-center rounded-md text-zinc-500 hover:bg-zinc-100 hover:text-zinc-900 dark:hover:bg-zinc-800 dark:hover:text-zinc-100",
        Progress = "h-2 w-full appearance-none overflow-hidden rounded-full bg-zinc-200 dark:bg-zinc-800 [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:bg-blue-600 [&::-moz-progress-bar]:bg-blue-600",
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly FileUploadClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Label = FieldLook.Shadcn.Label,
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        DropZone = "flex flex-col items-center justify-center gap-1 rounded-lg border-2 border-dashed border-input p-6 text-center transition-colors hover:bg-accent/50 has-[:focus-visible]:border-ring has-[:focus-visible]:ring-[3px] has-[:focus-visible]:ring-ring/50 data-[state=dragover]:border-primary data-[state=dragover]:bg-accent",
        Input = "flex w-full min-w-0 text-sm file:mr-3 file:inline-flex file:h-7 file:cursor-pointer file:rounded-md file:border-0 file:bg-secondary file:px-3 file:text-sm file:font-medium file:text-secondary-foreground",
        Prompt = "text-sm text-muted-foreground",
        PromptAction = "font-medium text-primary underline-offset-4",
        List = "grid gap-2",
        Item = "flex items-center gap-3 rounded-md border px-3 py-2 text-sm data-[state=failed]:border-destructive/50 data-[state=uploading]:opacity-70",
        FileName = "min-w-0 flex-1 truncate font-medium",
        FileSize = "shrink-0 text-muted-foreground",
        Remove = "inline-flex size-6 shrink-0 cursor-pointer items-center justify-center rounded-md opacity-70 transition-opacity hover:bg-accent hover:opacity-100",
        Progress = "h-2 w-full appearance-none overflow-hidden rounded-full bg-primary/20 [&::-webkit-progress-bar]:bg-transparent [&::-webkit-progress-value]:bg-primary [&::-moz-progress-bar]:bg-primary",
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public FileUploadClasses FileUpload { get; init; } = new();
}
