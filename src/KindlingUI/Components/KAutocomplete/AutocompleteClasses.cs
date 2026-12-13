using KindlingUI.Theming;

namespace KindlingUI;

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
        Root = FieldLook.Default.Root,
        Label = FieldLook.Default.Label,
        RequiredMark = FieldLook.Default.RequiredMark,
        Input = FieldLook.Default.Input,
        Select = FieldLook.Default.Select,
        Popup = "k-autocomplete__popup",
        Listbox = "k-autocomplete__listbox",
        Option = "k-autocomplete__option",
        Status = "k-autocomplete__status",
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly AutocompleteClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Label = FieldLook.Bootstrap.Label,
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Input = FieldLook.Bootstrap.Input,
        Select = FieldLook.Bootstrap.Select,
        Popup = "dropdown-menu p-1 shadow",
        Listbox = "",
        Option = "dropdown-item rounded-1",
        Status = "dropdown-item-text text-body-secondary small",
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly AutocompleteClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Label = FieldLook.Tailwind.Label,
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Input = FieldLook.Tailwind.Input,
        Select = FieldLook.Tailwind.Select,
        Popup = "rounded-md border border-zinc-200 bg-white p-1 text-zinc-900 shadow-lg dark:border-zinc-800 dark:bg-zinc-900 dark:text-zinc-100",
        Listbox = "flex flex-col",
        Option = "cursor-pointer select-none rounded-sm px-2 py-1.5 text-sm aria-selected:bg-zinc-100 data-[selected]:font-semibold dark:aria-selected:bg-zinc-800",
        Status = "px-2 py-1.5 text-sm text-zinc-500 dark:text-zinc-400",
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly AutocompleteClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Label = FieldLook.Shadcn.Label,
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Input = FieldLook.Shadcn.Input,
        Select = FieldLook.Shadcn.Select,
        Popup = "rounded-md border bg-popover p-1 text-popover-foreground shadow-md",
        Listbox = "flex flex-col",
        Option = "relative flex cursor-default items-center rounded-sm px-2 py-1.5 text-sm outline-hidden select-none aria-selected:bg-accent aria-selected:text-accent-foreground data-[selected]:font-medium",
        Status = "py-6 text-center text-sm text-muted-foreground",
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public AutocompleteClasses Autocomplete { get; init; } = new();
}
