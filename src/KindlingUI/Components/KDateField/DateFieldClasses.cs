using KindlingUI.Theming;

namespace KindlingUI;

/// <summary>The slots of <see cref="KDateField{TValue}"/>, <see cref="KDateTimeField{TValue}"/> and <see cref="KTimeField{TValue}"/>.</summary>
public sealed record DateFieldClasses
{
    public string? Root { get; init; }
    public string? Label { get; init; }
    public string? RequiredMark { get; init; }
    public string? Input { get; init; }
    public string? Hint { get; init; }
    public string? Error { get; init; }

    internal static readonly DateFieldClasses Default = new()
    {
        Root = FieldLook.Default.Root,
        Label = FieldLook.Default.Label,
        RequiredMark = FieldLook.Default.RequiredMark,
        Input = FieldLook.Default.Input,
        Hint = FieldLook.Default.Hint,
        Error = FieldLook.Default.Error,
    };

    internal static readonly DateFieldClasses Bootstrap = new()
    {
        Root = FieldLook.Bootstrap.Root,
        Label = FieldLook.Bootstrap.Label,
        RequiredMark = FieldLook.Bootstrap.RequiredMark,
        Input = FieldLook.Bootstrap.Input,
        Hint = FieldLook.Bootstrap.Hint,
        Error = FieldLook.Bootstrap.Error,
    };

    internal static readonly DateFieldClasses Tailwind = new()
    {
        Root = FieldLook.Tailwind.Root,
        Label = FieldLook.Tailwind.Label,
        RequiredMark = FieldLook.Tailwind.RequiredMark,
        Input = FieldLook.Tailwind.Input,
        Hint = FieldLook.Tailwind.Hint,
        Error = FieldLook.Tailwind.Error,
    };

    internal static readonly DateFieldClasses Shadcn = new()
    {
        Root = FieldLook.Shadcn.Root,
        Label = FieldLook.Shadcn.Label,
        RequiredMark = FieldLook.Shadcn.RequiredMark,
        Input = FieldLook.Shadcn.Input,
        Hint = FieldLook.Shadcn.Hint,
        Error = FieldLook.Shadcn.Error,
    };
}

public partial record KindlingTheme
{
    public DateFieldClasses DateField { get; init; } = new();
}
