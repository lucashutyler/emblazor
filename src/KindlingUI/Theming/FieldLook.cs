namespace KindlingUI.Theming;

/// <summary>
/// The parts every field shares (label, hint, error, text input), per built-in theme, so all field
/// components look alike within a theme. Each field's slot record reads from here.
/// </summary>
internal static class FieldLook
{
    public static class Default
    {
        public const string Root = "k-field";
        public const string Label = "k-field__label";
        public const string RequiredMark = "k-field__required";
        public const string Hint = "k-field__hint";
        public const string Error = "k-field__error";
        public const string Input = "k-input";
        public const string Textarea = "k-input k-textarea";
        public const string Select = "k-input k-select";
        public const string Group = "k-input-group";
        public const string Adornment = "k-input-group__addon";
    }

    public static class Bootstrap
    {
        public const string Root = "mb-3";
        public const string Label = "form-label";
        public const string RequiredMark = "text-danger ms-1";
        public const string Hint = "form-text";
        public const string Error = "invalid-feedback";
        public const string Input = "form-control";
        public const string Textarea = "form-control";
        public const string Select = "form-select";
        public const string Group = "input-group";
        public const string Adornment = "input-group-text";
    }

    public static class Tailwind
    {
        public const string Root = "grid gap-1.5";
        public const string Label = "text-sm font-medium text-zinc-900 dark:text-zinc-100";
        public const string RequiredMark = "ml-0.5 text-red-600 dark:text-red-400";
        public const string Hint = "text-sm text-zinc-500 dark:text-zinc-400";
        public const string Error = "text-sm font-medium text-red-600 dark:text-red-400";
        public const string Input = "block h-9 w-full min-w-0 rounded-md border border-zinc-300 bg-white px-3 text-sm text-zinc-900 shadow-sm placeholder:text-zinc-400 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 aria-invalid:focus:ring-red-500/30 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100";
        public const string Textarea = "block min-h-20 w-full rounded-md border border-zinc-300 bg-white px-3 py-2 text-sm text-zinc-900 shadow-sm placeholder:text-zinc-400 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100";
        public const string Select = "block h-9 w-full rounded-md border border-zinc-300 bg-white px-3 pr-8 text-sm text-zinc-900 shadow-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-500/30 disabled:cursor-not-allowed disabled:opacity-50 aria-invalid:border-red-500 dark:border-zinc-700 dark:bg-zinc-900 dark:text-zinc-100";
        public const string Group = "flex items-stretch [&>*:not(:first-child)]:-ml-px [&>*:not(:first-child)]:rounded-l-none [&>*:not(:last-child)]:rounded-r-none";
        public const string Adornment = "inline-flex items-center rounded-md border border-zinc-300 bg-zinc-50 px-3 text-sm text-zinc-500 dark:border-zinc-700 dark:bg-zinc-800 dark:text-zinc-400";
    }

    public static class Shadcn
    {
        public const string Root = "grid gap-2";
        public const string Label = "flex items-center gap-1 text-sm leading-none font-medium select-none";
        public const string RequiredMark = "text-destructive";
        public const string Hint = "text-muted-foreground text-sm";
        public const string Error = "text-destructive text-sm";
        public const string Input = "flex h-9 w-full min-w-0 rounded-md border border-input bg-transparent px-3 py-1 text-base shadow-xs transition-[color,box-shadow] outline-none placeholder:text-muted-foreground selection:bg-primary selection:text-primary-foreground disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 md:text-sm dark:bg-input/30 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive";
        public const string Textarea = "flex field-sizing-content min-h-16 w-full rounded-md border border-input bg-transparent px-3 py-2 text-base shadow-xs transition-[color,box-shadow] outline-none placeholder:text-muted-foreground disabled:cursor-not-allowed disabled:opacity-50 md:text-sm dark:bg-input/30 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive";
        public const string Select = "flex h-9 w-full items-center justify-between gap-2 rounded-md border border-input bg-transparent px-3 py-2 text-sm whitespace-nowrap shadow-xs transition-[color,box-shadow] outline-none disabled:cursor-not-allowed disabled:opacity-50 dark:bg-input/30 dark:hover:bg-input/50 focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 aria-invalid:border-destructive";
        public const string Group = "flex items-stretch [&>*:not(:first-child)]:-ml-px [&>*:not(:first-child)]:rounded-l-none [&>*:not(:last-child)]:rounded-r-none";
        public const string Adornment = "inline-flex items-center rounded-md border border-input bg-muted px-3 text-sm text-muted-foreground";
    }
}
