using KindlingUI.Theming;

namespace KindlingUI;

public sealed record SwitchClasses
{
    public string? Root { get; init; }

    /// <summary>The element around the switch and its label.</summary>
    public string? Control { get; init; }

    /// <summary>The element around the checkbox and the thumb, which themes position the thumb in.</summary>
    public string? Track { get; init; }

    /// <summary>The checkbox itself (<c>role="switch"</c>), usually drawn as the track.</summary>
    public string? Input { get; init; }

    /// <summary>A decorative element after the checkbox, for themes that draw the thumb separately.</summary>
    public string? Thumb { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly SwitchClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Control = "k-choice",
        Track = "k-switch",
        Input = "k-switch__input",
        Thumb = "k-switch__thumb",
        Label = "k-choice__label",
        RequiredMark = FieldLook.Default.RequiredMark,
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly SwitchClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Control = "form-check form-switch",
        Track = "",
        Input = "form-check-input",
        Thumb = "d-none",
        Label = "form-check-label",
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly SwitchClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Control = "flex items-center gap-2",
        Track = "relative inline-flex h-5 w-9 shrink-0",
        Input = "peer absolute inset-0 m-0 size-full cursor-pointer appearance-none rounded-full bg-zinc-300 transition-colors checked:bg-blue-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:outline-2 aria-invalid:outline-red-500 dark:bg-zinc-700",
        Thumb = "pointer-events-none absolute top-0.5 left-0.5 size-4 rounded-full bg-white shadow-sm transition-transform peer-checked:translate-x-4",
        Label = "text-sm font-medium text-zinc-900 select-none dark:text-zinc-100",
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly SwitchClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Control = "flex items-center gap-3",
        Track = "relative inline-flex h-[1.15rem] w-8 shrink-0",
        Input = "peer absolute inset-0 m-0 size-full cursor-pointer appearance-none rounded-full border border-transparent bg-input shadow-xs transition-all outline-none checked:bg-primary focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-input/80 aria-invalid:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40",
        Thumb = "pointer-events-none absolute top-1/2 left-px size-4 -translate-y-1/2 rounded-full bg-background ring-0 transition-transform peer-checked:translate-x-[calc(100%-2px)] dark:bg-foreground dark:peer-checked:bg-primary-foreground",
        Label = "text-sm leading-none font-medium select-none",
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public SwitchClasses Switch { get; init; } = new();
}
