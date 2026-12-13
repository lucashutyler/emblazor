using KindlingUI.Theming;

namespace KindlingUI;

public sealed record NumericFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Group { get; init; }
    public string? Adornment { get; init; }
    public string? Input { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly NumericFieldClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Label = FieldLook.Default.Label,
        RequiredMark = FieldLook.Default.RequiredMark,
        Group = FieldLook.Default.Group,
        Adornment = FieldLook.Default.Adornment,
        Input = FieldLook.Default.Input,
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly NumericFieldClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Label = FieldLook.Bootstrap.Label,
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Group = FieldLook.Bootstrap.Group,
        Adornment = FieldLook.Bootstrap.Adornment,
        Input = FieldLook.Bootstrap.Input,
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly NumericFieldClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Label = FieldLook.Tailwind.Label,
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Group = FieldLook.Tailwind.Group,
        Adornment = FieldLook.Tailwind.Adornment,
        Input = FieldLook.Tailwind.Input,
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly NumericFieldClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Label = FieldLook.Shadcn.Label,
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Group = FieldLook.Shadcn.Group,
        Adornment = FieldLook.Shadcn.Adornment,
        Input = FieldLook.Shadcn.Input,
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public NumericFieldClasses NumericField { get; init; } = new();
}
