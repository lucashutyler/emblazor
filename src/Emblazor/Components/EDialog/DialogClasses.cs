namespace Emblazor;

public sealed record DialogClasses
{
    public string? Root { get; init; }
    public string? Panel { get; init; }
    public string? Header { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Body { get; init; }
    public string? Footer { get; init; }
    public string? Close { get; init; }

    internal static readonly DialogClasses Default = new()
    {
        Root = "e-dialog",
        Panel = "e-dialog__content",
        Header = "e-dialog__header",
        Title = "e-dialog__title",
        Description = "e-dialog__description",
        Body = "e-dialog__body",
        Footer = "e-dialog__footer",
        Close = "e-dialog__close",
    };

    internal static readonly DialogClasses Bootstrap = new()
    {
        Root = "e-bs-dialog border-0 p-0 bg-transparent",
        Panel = "modal-content shadow",
        Header = "modal-header",
        Title = "modal-title fs-5",
        Description = "text-body-secondary small mb-0",
        Body = "modal-body",
        Footer = "modal-footer",
        Close = "btn-close",
    };

    internal static readonly DialogClasses Tailwind = new()
    {
        Root = "m-auto w-full max-w-lg rounded-xl bg-transparent p-0 backdrop:bg-black/50 backdrop:backdrop-blur-[1px]",
        Panel = "relative flex flex-col gap-4 rounded-xl border border-zinc-200 bg-white p-6 text-zinc-900 shadow-xl dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100",
        Header = "flex flex-col gap-1.5 pr-8",
        Title = "text-lg font-semibold leading-none",
        Description = "text-sm text-zinc-500 dark:text-zinc-400",
        Body = "text-sm",
        Footer = "flex flex-col-reverse gap-2 sm:flex-row sm:justify-end",
        Close = "absolute right-4 top-4 inline-flex size-7 items-center justify-center rounded-md text-zinc-500 hover:bg-zinc-100 hover:text-zinc-900 dark:hover:bg-zinc-800 dark:hover:text-zinc-100 cursor-pointer",
    };

    internal static readonly DialogClasses Shadcn = new()
    {
        Root = "m-auto w-full max-w-lg rounded-lg bg-transparent p-0 backdrop:bg-black/50",
        Panel = "relative grid gap-4 rounded-lg border bg-background p-6 text-foreground shadow-lg",
        Header = "flex flex-col gap-2 text-center sm:text-left pr-8",
        Title = "text-lg leading-none font-semibold",
        Description = "text-muted-foreground text-sm",
        Body = "text-sm",
        Footer = "flex flex-col-reverse gap-2 sm:flex-row sm:justify-end",
        Close = "absolute top-4 right-4 inline-flex size-6 items-center justify-center rounded-xs opacity-70 transition-opacity hover:opacity-100 focus-visible:ring-[3px] focus-visible:ring-ring/50 focus-visible:outline-hidden cursor-pointer",
    };
}

public partial record EmblazorTheme
{
    public DialogClasses Dialog { get; init; } = new();
}
