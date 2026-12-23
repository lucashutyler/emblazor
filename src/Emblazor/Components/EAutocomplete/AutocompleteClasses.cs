namespace Emblazor;

public sealed record AutocompleteClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }

    /// <summary>The text input: the combobox, and the plain input a server search falls back to without JavaScript.</summary>
    public string? Input { get; init; }

    /// <summary>The native select a static list falls back to without JavaScript.</summary>
    public string? Select { get; init; }

    /// <summary>The popover that holds the listbox and the status line.</summary>
    public string? Popup { get; init; }
    public string? Listbox { get; init; }

    /// <summary>An option. The highlighted one has <c>aria-selected="true"</c>; the current value has <c>data-selected</c>.</summary>
    public string? Option { get; init; }

    /// <summary>The "Searching…" and "No matches" line.</summary>
    public string? Status { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly AutocompleteClasses Default = new()
    {
        Popup = "e-autocomplete__popup",
        Listbox = "e-autocomplete__listbox",
        Option = "e-autocomplete__option",
        Status = "e-autocomplete__status",
    };

    internal static readonly AutocompleteClasses Bootstrap = new()
    {
        Popup = "dropdown-menu p-1 shadow",
        Listbox = "",
        Option = "dropdown-item rounded-1",
        Status = "dropdown-item-text text-body-secondary small",
    };

    internal static readonly AutocompleteClasses Tailwind = new()
    {
        Popup = "rounded-md border border-zinc-200 bg-white p-1 text-zinc-900 shadow-lg dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100",
        Listbox = "flex flex-col",
        Option = "cursor-pointer select-none rounded-sm px-2 py-1.5 text-sm aria-selected:bg-zinc-100 data-[selected]:font-semibold dark:aria-selected:bg-zinc-800",
        Status = "px-2 py-1.5 text-sm text-zinc-500 dark:text-zinc-400",
    };

    internal static readonly AutocompleteClasses Shadcn = new()
    {
        Popup = "rounded-md border bg-popover p-1 text-popover-foreground shadow-md",
        Listbox = "flex flex-col",
        Option = "relative flex cursor-default items-center rounded-sm px-2 py-1.5 text-sm outline-hidden select-none aria-selected:bg-accent aria-selected:text-accent-foreground data-[selected]:font-medium",
        Status = "py-6 text-center text-sm text-muted-foreground",
    };
}

public partial record EmblazorTheme
{
    public AutocompleteClasses Autocomplete { get; init; } = new();
}
