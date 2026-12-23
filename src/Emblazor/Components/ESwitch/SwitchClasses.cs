namespace Emblazor;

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
        Control = "e-choice",
        Track = "e-switch",
        Input = "e-switch__input",
        Thumb = "e-switch__thumb",
        Label = "e-choice__label",
    };

    internal static readonly SwitchClasses Bootstrap = new()
    {
        Control = "form-check form-switch",
        Track = "",
        Input = "form-check-input",
        Thumb = "d-none",
        Label = "form-check-label",
    };

    internal static readonly SwitchClasses Tailwind = new()
    {
        Control = "flex items-center gap-2",
        Track = "relative inline-flex h-5 w-9 shrink-0",
        Input = "peer absolute inset-0 m-0 size-full cursor-pointer appearance-none rounded-full bg-zinc-300 transition-colors checked:bg-blue-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:outline-2 aria-invalid:outline-red-500 dark:bg-zinc-700 forced-colors:forced-color-adjust-none forced-colors:border forced-colors:border-[CanvasText] forced-colors:bg-[Canvas] forced-colors:checked:bg-[Highlight]",
        Thumb = "pointer-events-none absolute top-0.5 start-0.5 size-4 rounded-full bg-white shadow-sm transition-transform peer-checked:translate-x-4 rtl:peer-checked:-translate-x-4 forced-colors:forced-color-adjust-none forced-colors:bg-[CanvasText] forced-colors:peer-checked:bg-[HighlightText]",
        Label = "text-sm font-medium text-zinc-900 select-none [[data-disabled]_&]:cursor-not-allowed [[data-disabled]_&]:opacity-50 dark:text-zinc-100",
    };

    internal static readonly SwitchClasses Shadcn = new()
    {
        Control = "flex items-center gap-3",
        Track = "relative inline-flex h-[1.15rem] w-8 shrink-0",
        Input = "peer absolute inset-0 m-0 size-full cursor-pointer appearance-none rounded-full border border-transparent bg-input shadow-xs transition-all focus-visible:outline-hidden checked:bg-primary focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-input/80 aria-invalid:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 forced-colors:forced-color-adjust-none forced-colors:border forced-colors:border-[CanvasText] forced-colors:bg-[Canvas] forced-colors:checked:bg-[Highlight]",
        Thumb = "pointer-events-none absolute top-1/2 start-px size-4 -translate-y-1/2 rounded-full bg-background ring-0 transition-transform peer-checked:translate-x-[calc(100%-2px)] rtl:peer-checked:-translate-x-[calc(100%-2px)] dark:bg-foreground dark:peer-checked:bg-primary-foreground forced-colors:forced-color-adjust-none forced-colors:bg-[CanvasText] forced-colors:peer-checked:bg-[HighlightText]",
        Label = "text-sm leading-none font-medium select-none [[data-disabled]_&]:cursor-not-allowed [[data-disabled]_&]:opacity-50",
    };
}

public partial record EmblazorTheme
{
    public SwitchClasses Switch { get; init; } = new();
}
