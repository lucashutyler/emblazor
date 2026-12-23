using Emblazor.Actions;
using Emblazor.Binding;
using Emblazor.Forms;
using Emblazor.Theming;
using Microsoft.Extensions.Primitives;

namespace Emblazor;

/// <summary>
/// A text input that suggests options as the user types (the WAI-ARIA combobox pattern). Options come from a
/// static list, filtered in the browser, or from the server through <see cref="OnSearch"/>. The chosen option's
/// value posts under the field's name while the input shows the option's text. Options can be any type: a type
/// that can't be read back from a string needs <see cref="OptionValue"/>.
/// </summary>
/// <remarks>
/// Without JavaScript a static list is a native select (a text input with a datalist when
/// <see cref="AllowCustomValue"/> is set), and a server search is a plain text input. It posts what was typed, which
/// without <see cref="AllowCustomValue"/> has to be the full text of exactly one option.
/// </remarks>
public partial class EAutocomplete<TValue>
{
    /// <summary>
    /// The options to choose from, filtered in the browser as the user types. Use either this or <see cref="OnSearch"/>.
    /// Unless <see cref="AllowCustomValue"/> is set, only these values and the current one are accepted when posted,
    /// so load them on action requests too.
    /// </summary>
    [Parameter] public IEnumerable<TValue>? Options { get; set; }

    /// <summary>The text shown for a value. Defaults to the value's display text (an enum's [Display] name, for example).</summary>
    [Parameter] public Func<TValue, string?>? OptionText { get; set; }

    /// <summary>
    /// The key a value posts as, such as <c>product => product.Sku</c>, for values that are whole objects. It has to
    /// be unique among the options and stable between requests. The posted key binds the option that has it, or the
    /// current value.
    /// </summary>
    [Parameter] public Func<TValue, string?>? OptionValue { get; set; }

    /// <summary>
    /// With <see cref="OnSearch"/> and <see cref="OptionValue"/>: the value that has a key, since a server search
    /// leaves no list to look it up in. Return nothing for a key the user may not choose; the posted value is
    /// untrusted.
    /// </summary>
    [Parameter] public Func<string, Task<TValue?>>? FindValue { get; set; }

    /// <summary>
    /// Searches on the server as the user types: add matching options to the <see cref="AutocompleteSearch"/>.
    /// Requests are debounced and a newer search cancels an older one.
    /// </summary>
    [Parameter] public EventCallback<AutocompleteSearch> OnSearch { get; set; }

    /// <summary>How many characters must be typed before <see cref="OnSearch"/> runs.</summary>
    [Parameter] public int MinSearchLength { get; set; } = 1;

    /// <summary>
    /// Keeps typed text that matches no option as the value itself. Without it, leaving the field restores the
    /// last chosen option. Meant for string values.
    /// </summary>
    [Parameter] public bool AllowCustomValue { get; set; }

    /// <summary>Shown in the empty input.</summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>Classes added to the theme's for this instance.</summary>
    [Parameter] public AutocompleteClasses? Classes { get; set; }

    private protected override string ComponentName => "EAutocomplete";

    private bool IsServerSearch => OnSearch.HasDelegate;

    private string LabelId => InputId + "-label";

    private string ComboboxId => InputId + "-combobox";

    private string PopupId => InputId + "-popup";

    private string ListboxId => InputId + "-listbox";

    private string DatalistId => InputId + "-options";

    // A control character can't be typed into a text input or be a key.
    private const string NoSuchOption = "\u0001";

    private TValue? _found;
    private string? _typedKey;

    private string SearchFormName => InputFormName.For("eautocomplete-search", InputName);

    private string? SaveButtonClass => Css.Join(Theme.Button.Root, Theme.Button.Secondary, Theme.Button.Small);

    /// <summary>The input's text: the chosen option's text, or what was posted if it didn't convert.</summary>
    private string DisplayText
    {
        get
        {
            var posted = CurrentInputValue;
            return Value is null || posted != FormatValue(Value) ? posted ?? "" : TextFor(Value);
        }
    }

    private RenderFragment? SearchFormTemplate => IsServerSearch ? RenderSearchForm : null;

    protected override void OnParametersSet()
    {
        if (Options is not null && OnSearch.HasDelegate)
        {
            throw new InvalidOperationException("An EAutocomplete takes either Options or OnSearch, not both.");
        }

        if (OptionValue is not null)
        {
            if (AllowCustomValue)
            {
                throw new InvalidOperationException("An EAutocomplete with AllowCustomValue takes the typed text as its value, so it can't have an OptionValue.");
            }

            if (OnSearch.HasDelegate && FindValue is null)
            {
                throw new InvalidOperationException("An EAutocomplete with OnSearch and OptionValue needs FindValue, to turn a posted key back into its value.");
            }
        }
        else if ((Options is not null || OnSearch.HasDelegate) && !ValueConverter.CanConvert(typeof(TValue)))
        {
            throw new InvalidOperationException($"An EAutocomplete can't read a {typeof(TValue).Name} back from a posted string. Set OptionValue to a unique key of each option.");
        }

        base.OnParametersSet();
    }

    protected override string? FormatValue(TValue? value) =>
        value is null || OptionValue is null ? base.FormatValue(value) : OptionValue(value);

    private protected override async Task PrepareParseAsync(StringValues posted)
    {
        var key = posted.Count > 0 ? posted[0] : null;
        _typedKey = null;
        var typed = !PageRequest.IsAction && IsServerSearch && !AllowCustomValue && !string.IsNullOrWhiteSpace(key);
        if (typed)
        {
            _typedKey = key = await KeyForTextAsync(key!.Trim());
        }

        _found = FindValue is null || string.IsNullOrEmpty(key) || TryMatch(key, out _) ? default : await FindValue(key);
    }

    // Without JavaScript a server search is a text input, so what it posts is an option's text, not its key. Only a
    // text that names exactly one option stands for it; otherwise the text stays, and is refused.
    private async Task<string> KeyForTextAsync(string text)
    {
        if (Value is not null && text == TextFor(Value))
        {
            return FormatValue(Value) ?? "";
        }

        var search = new AutocompleteSearch(text, typeof(TValue), value => FormatValue((TValue)value));
        if (text.Length >= MinSearchLength)
        {
            await OnSearch.InvokeAsync(search);
        }

        var named = search.Options.Where(option => option.Text.Trim().Equals(text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        return named.Count == 1 ? named[0].Value : NoSuchOption;
    }

    private bool TryMatch(string key, out TValue? match)
    {
        foreach (var option in (Options ?? []).Append(Value).Append(_found))
        {
            if (option is not null && FormatValue(option) == key)
            {
                match = option;
                return true;
            }
        }

        match = default;
        return false;
    }

    // Posted values are untrusted: only what the field offered binds, which includes the value it already had.
    protected override bool TryParse(StringValues posted, out TValue? value, out string? error)
    {
        var input = _typedKey ?? (posted.Count > 0 ? posted[0] : null);
        if (input == NoSuchOption)
        {
            value = default;
            error = Strings.TypeAnOption;
            return false;
        }

        if (OptionValue is not null)
        {
            error = null;
            if (string.IsNullOrEmpty(input) && default(TValue) is null)
            {
                value = default;
                return true;
            }

            if (!string.IsNullOrEmpty(input) && TryMatch(input, out value))
            {
                return true;
            }

            value = default;
            error = Strings.InvalidValue;
            return false;
        }

        if (AllowCustomValue || Options is null || string.IsNullOrEmpty(input)
            || input == FormatValue(Value) || Options.Any(option => FormatValue(option) == input))
        {
            return base.TryParse(input, out value, out error);
        }

        value = default;
        error = Strings.InvalidValue;
        return false;
    }

    private string TextFor(TValue value) => OptionText?.Invoke(value) ?? ValueConverter.ToDisplay(value, null, Strings);

    private List<OptionItem> BuildOptions()
    {
        var current = CurrentInputValue;
        var items = new List<OptionItem>();
        foreach (var option in Options ?? [])
        {
            var value = FormatValue(option) ?? "";
            items.Add(new OptionItem(value, TextFor(option), value == current));
        }

        // A value missing from the list still has to round-trip through the select, or a post would clear it.
        if (!AllowCustomValue && Value is not null && FormatValue(Value) is { Length: > 0 } formatted && formatted == current && !items.Any(i => i.Selected))
        {
            items.Insert(0, new OptionItem(formatted, TextFor(Value), true));
        }

        return items;
    }

    /// <summary>
    /// The search action's form sits in a template: the field may be inside a form, and forms can't nest. The
    /// runtime posts a detached copy, which needs nothing from the page but the token and handler name it carries.
    /// </summary>
    private void RenderSearchForm(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "template");
        builder.AddAttribute(1, "data-e-search-form");
        builder.AddContent(2, ActionFormFragment(SearchFormName, HandleSearchAsync, ComponentName, Name is not null, inPlace: true));
        builder.CloseElement();
    }

    private async Task HandleSearchAsync(EmblazorAction action)
    {
        if (Disabled)
        {
            RefuseDisabled();
            return;
        }

        if (action.Type != "search")
        {
            PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, Strings.UnknownAction));
            return;
        }

        var search = new AutocompleteSearch((action.Single("e.query") ?? "").Trim(), typeof(TValue), value => FormatValue((TValue)value));
        if (search.Query.Length >= MinSearchLength)
        {
            await OnSearch.InvokeAsync(search);
        }

        PageRequest.SetResult(ActionResponse.Success(new { options = search.Options }));
    }

    private readonly record struct OptionItem(string Value, string Text, bool Selected);
}
