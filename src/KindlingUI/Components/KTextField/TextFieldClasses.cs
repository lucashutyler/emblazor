using KindlingUI.Theming;

namespace KindlingUI;

public sealed record TextFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Group { get; init; }
    public string? Adornment { get; init; }
    public string? Input { get; init; }
    public string? Textarea { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly TextFieldClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Label = FieldLook.Default.Label,
        RequiredMark = FieldLook.Default.RequiredMark,
        Group = FieldLook.Default.Group,
        Adornment = FieldLook.Default.Adornment,
        Input = FieldLook.Default.Input,
        Textarea = FieldLook.Default.Textarea,
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly TextFieldClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Label = FieldLook.Bootstrap.Label,
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Group = FieldLook.Bootstrap.Group,
        Adornment = FieldLook.Bootstrap.Adornment,
        Input = FieldLook.Bootstrap.Input,
        Textarea = FieldLook.Bootstrap.Textarea,
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly TextFieldClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Label = FieldLook.Tailwind.Label,
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Group = FieldLook.Tailwind.Group,
        Adornment = FieldLook.Tailwind.Adornment,
        Input = FieldLook.Tailwind.Input,
        Textarea = FieldLook.Tailwind.Textarea,
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly TextFieldClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Label = FieldLook.Shadcn.Label,
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Group = FieldLook.Shadcn.Group,
        Adornment = FieldLook.Shadcn.Adornment,
        Input = FieldLook.Shadcn.Input,
        Textarea = FieldLook.Shadcn.Textarea,
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public TextFieldClasses TextField { get; init; } = new();
}
