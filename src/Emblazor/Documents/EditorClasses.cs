using Emblazor.Theming;

namespace Emblazor;

/// <summary>What the document tools have in common around their content: the toolbar, the status and the notices.</summary>
public sealed record EditorClasses
{
    /// <summary>Has <c>data-state</c>: saved, unsaved, saving, retrying or disconnected.</summary>
    public string? Root { get; init; }
    public string? Toolbar { get; init; }
    public string? Group { get; init; }

    /// <summary>A toolbar button. Pressed ones have <c>aria-pressed="true"</c>.</summary>
    public string? Button { get; init; }
    public string? Select { get; init; }

    /// <summary>The label around a color input.</summary>
    public string? Color { get; init; }
    public string? Status { get; init; }

    /// <summary>Edits that weren't kept, and what to do when saving has stopped.</summary>
    public string? Notice { get; init; }
    public string? NoticeButton { get; init; }

    /// <summary>These with one tool's own added, as its theme record holds them.</summary>
    internal EditorClasses With(EditorClasses? tool) => tool is null ? this : new()
    {
        Root = Css.Join(Root, tool.Root),
        Toolbar = Css.Join(Toolbar, tool.Toolbar),
        Group = Css.Join(Group, tool.Group),
        Button = Css.Join(Button, tool.Button),
        Select = Css.Join(Select, tool.Select),
        Color = Css.Join(Color, tool.Color),
        Status = Css.Join(Status, tool.Status),
        Notice = Css.Join(Notice, tool.Notice),
        NoticeButton = Css.Join(NoticeButton, tool.NoticeButton),
    };

    internal static readonly EditorClasses Default = new()
    {
        Root = "e-editor",
        Toolbar = "e-editor__toolbar",
        Group = "e-editor__group",
        Button = "e-editor__button",
        Select = "e-editor__select",
        Color = "e-editor__color",
        Status = "e-editor__status",
        Notice = "e-editor__notice",
        NoticeButton = "e-btn e-btn--outline e-btn--sm",
    };

    internal static readonly EditorClasses Bootstrap = new()
    {
        Root = "e-bs-editor card",
        Toolbar = "card-header d-flex flex-wrap align-items-center gap-2 p-2",
        Group = "d-flex align-items-center gap-1",
        Button = "btn btn-sm btn-outline-secondary border-0 e-bs-editor-button",
        Select = "form-select form-select-sm w-auto",
        Color = "btn btn-sm btn-outline-secondary border-0 d-inline-flex align-items-center gap-1 e-bs-editor-color",
        Status = "card-footer text-body-secondary small py-1 px-2 mb-0",
        Notice = "alert alert-warning rounded-0 border-start-0 border-end-0 mb-0 py-2",
        NoticeButton = "btn btn-sm btn-outline-secondary",
    };

    internal static readonly EditorClasses Tailwind = new()
    {
        Root = "flex flex-col overflow-hidden rounded-lg border border-zinc-200 bg-white text-sm text-zinc-900 dark:border-zinc-800 dark:bg-zinc-950 dark:text-zinc-100",
        Toolbar = "flex flex-wrap items-center gap-2 border-b border-zinc-200 bg-zinc-50 p-1.5 dark:border-zinc-800 dark:bg-zinc-900",
        Group = "flex items-center gap-0.5",
        Button = "inline-flex h-8 min-w-8 cursor-pointer items-center justify-center gap-1 rounded px-2 text-sm hover:bg-zinc-200 focus-visible:outline-2 focus-visible:outline-blue-500 disabled:pointer-events-none disabled:opacity-40 aria-pressed:bg-blue-100 aria-pressed:text-blue-800 dark:hover:bg-zinc-800 dark:aria-pressed:bg-blue-950 dark:aria-pressed:text-blue-200 data-[command=bold]:font-bold data-[command=italic]:italic data-[command=underline]:underline data-[command=strike]:line-through",
        Select = "h-8 rounded border border-zinc-300 bg-white px-2 text-sm dark:border-zinc-700 dark:bg-zinc-950",
        Color = "inline-flex h-8 cursor-pointer items-center gap-1 rounded px-2 hover:bg-zinc-200 dark:hover:bg-zinc-800 [&>input]:size-4 [&>input]:cursor-pointer [&>input]:border-0 [&>input]:bg-transparent [&>input]:p-0",
        Status = "border-t border-zinc-200 px-3 py-1.5 text-xs text-zinc-500 dark:border-zinc-800 dark:text-zinc-400 [[data-state=disconnected]>&]:bg-red-50 [[data-state=disconnected]>&]:text-red-800 dark:[[data-state=disconnected]>&]:bg-red-950 dark:[[data-state=disconnected]>&]:text-red-200 [[data-state=retrying]>&]:text-amber-700 dark:[[data-state=retrying]>&]:text-amber-400",
        Notice = "grid gap-2 border-t border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900 dark:border-amber-900 dark:bg-amber-950 dark:text-amber-100",
        NoticeButton = "inline-flex h-8 cursor-pointer items-center rounded-md border border-zinc-300 bg-white px-3 text-sm font-medium text-zinc-900 hover:bg-zinc-50 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100 dark:hover:bg-zinc-800",
    };

    internal static readonly EditorClasses Shadcn = new()
    {
        Root = "flex flex-col overflow-hidden rounded-md border bg-background text-sm text-foreground",
        Toolbar = "flex flex-wrap items-center gap-2 border-b bg-muted/50 p-1.5",
        Group = "flex items-center gap-0.5",
        Button = "inline-flex h-8 min-w-8 cursor-pointer items-center justify-center gap-1 rounded-md px-2 text-sm hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 focus-visible:outline-hidden disabled:pointer-events-none disabled:opacity-50 aria-pressed:bg-accent aria-pressed:text-accent-foreground data-[command=bold]:font-bold data-[command=italic]:italic data-[command=underline]:underline data-[command=strike]:line-through",
        Select = "h-8 rounded-md border border-input bg-background px-2 text-sm shadow-xs dark:bg-input/30",
        Color = "inline-flex h-8 cursor-pointer items-center gap-1 rounded-md px-2 hover:bg-accent [&>input]:size-4 [&>input]:cursor-pointer [&>input]:border-0 [&>input]:bg-transparent [&>input]:p-0",
        Status = "border-t px-3 py-1.5 text-xs text-muted-foreground [[data-state=disconnected]>&]:bg-destructive/10 [[data-state=disconnected]>&]:text-destructive [[data-state=retrying]>&]:text-destructive",
        Notice = "grid gap-2 border-t bg-muted px-3 py-2 text-sm",
        NoticeButton = "inline-flex h-8 cursor-pointer items-center rounded-md border bg-background px-3 text-sm font-medium shadow-xs hover:bg-accent hover:text-accent-foreground",
    };
}

public sealed partial record EmblazorTheme
{
    public EditorClasses Editor { get; init; } = new();
}
