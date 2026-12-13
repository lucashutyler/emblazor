using KindlingUI.Binding;
using Microsoft.Extensions.Options;

namespace KindlingUI;

/// <summary>
/// One choice of a <see cref="KSelect{TValue}"/> or <see cref="KRadioGroup{TValue}"/>, matched by its posted value,
/// so <c>&lt;KOption Value="p.Id"&gt;</c> also works in a field bound to <c>int?</c>.
/// </summary>
public sealed class KOption<TValue> : ComponentBase, IOption, IDisposable
{
    private IOptionHost? _host;

    /// <summary>The value this option binds when chosen.</summary>
    [Parameter, EditorRequired] public TValue Value { get; set; } = default!;

    /// <summary>The option's text. Defaults to the value's display text, e.g. an enum's [Display(Name)].</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Shows the option but doesn't let people choose it. A posted disabled option is rejected.</summary>
    [Parameter] public bool Disabled { get; set; }

    [CascadingParameter] private IOptionHost? Host { get; set; }

    [Inject] private IOptions<KindlingOptions> Options { get; set; } = default!;

    string IOption.InputValue => ValueConverter.ToInputValue(Value) ?? "";

    RenderFragment IOption.Text => ChildContent ?? (builder => builder.AddContent(0, ValueConverter.ToDisplay(Value, null, Options.Value.Strings)));

    bool IOption.Disabled => Disabled;

    protected override void OnInitialized()
    {
        _host = Host ?? throw new InvalidOperationException("KOption must be placed inside a KSelect or KRadioGroup.");
        _host.Add(this);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, _host!.Render(this));

    public void Dispose() => _host?.Remove(this);
}

internal interface IOption
{
    /// <summary>The value as it's posted.</summary>
    string InputValue { get; }

    RenderFragment Text { get; }

    bool Disabled { get; }
}

/// <summary>A field whose choices are <see cref="KOption{TValue}"/> children. The field decides how each one renders.</summary>
internal interface IOptionHost
{
    void Add(IOption option);

    void Remove(IOption option);

    RenderFragment Render(IOption option);
}
