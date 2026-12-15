using Emblazor.Binding;
using Microsoft.Extensions.Options;

namespace Emblazor;

/// <summary>
/// One choice of an <see cref="ESelect{TValue}"/> or <see cref="ERadioGroup{TValue}"/>, matched by its posted value,
/// so <c>&lt;EOption Value="p.Id"&gt;</c> also works in a field bound to <c>int?</c>.
/// </summary>
public sealed class EOption<TValue> : ComponentBase, IOption, IDisposable
{
    private IOptionHost? _host;

    /// <summary>The value this option binds when chosen.</summary>
    [Parameter, EditorRequired] public TValue Value { get; set; } = default!;

    /// <summary>The option's text. Defaults to the value's display text, e.g. an enum's [Display(Name)].</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Shows the option but doesn't let people choose it. A posted disabled option is rejected.</summary>
    [Parameter] public bool Disabled { get; set; }

    [CascadingParameter] private IOptionHost? Host { get; set; }

    [Inject] private IOptions<EmblazorOptions> Options { get; set; } = default!;

    string IOption.InputValue => ValueConverter.ToInputValue(Value) ?? "";

    RenderFragment IOption.Text => ChildContent ?? (builder => builder.AddContent(0, ValueConverter.ToDisplay(Value, null, Options.Value.Strings)));

    bool IOption.Disabled => Disabled;

    protected override void OnInitialized()
    {
        _host = Host ?? throw new InvalidOperationException("EOption must be placed inside an ESelect or ERadioGroup.");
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

/// <summary>A field whose choices are <see cref="EOption{TValue}"/> children. The field decides how each one renders.</summary>
internal interface IOptionHost
{
    void Add(IOption option);

    void Remove(IOption option);

    RenderFragment Render(IOption option);
}
