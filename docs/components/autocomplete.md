# Autocomplete

A combobox that suggests options as you type: a static list filtered in the browser, or a debounced search on the server that returns compact JSON.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/autocomplete) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/AutocompleteDemo.razor)

## Static options

Filtered in the browser as you type, with no requests. Without JavaScript it's a native select.

```razor
<div class="demo-stack">
    <EAutocomplete Name="country" Label="Country" Options="Countries" Placeholder="Start typing a country"
                   Hint="Arrow keys move, Enter picks, Escape closes." />
    <EAutocomplete Name="department" Label="Department" Options="Enum.GetValues<Department>()" Value="Department.Design" />
</div>
```

## Server search

OnSearch runs on the server after a short pause in typing; a newer search cancels the one in flight. Without JavaScript it's a text input that posts what was typed.

```razor
<div class="demo-stack">
    <EAutocomplete TValue="int?" Name="person" Label="Person" OnSearch="SearchPeople" OptionText="PersonName" MinSearchLength="2"
                   Placeholder="Type two letters of a name" />
    <EAutocomplete TValue="string" Name="broken" Label="A search that fails" OnSearch="FailSearch"
                   Hint="The error is shown in the list; the field keeps working." />
</div>
```

## In a form

The chosen value posts under the field's name and binds like any other field. AllowCustomValue keeps text that matches no option.

```razor
<EForm Model="Assignment" Name="assignment" OnValidSubmit="Assign">
    <EAutocomplete @bind-Value="Assignment.PersonId" OnSearch="SearchPeople" OptionText="PersonName" />
    <EAutocomplete @bind-Value="Assignment.Department" Options="Enum.GetValues<Department>()" Label="Department" />
    <EAutocomplete @bind-Value="Assignment.City" Options="Cities" AllowCustomValue Label="City" Hint="Pick one or type your own." />
    <EButton Type="ButtonType.Submit">Assign</EButton>
</EForm>
```

## Saves on change

Outside a form, OnChange saves the choice as soon as it's made.

```razor
<EAutocomplete TValue="Department" Name="team" Label="Team" Options="Enum.GetValues<Department>()" Value="Department.Sales"
               OnChange="SaveTeam" Hint="People Ops is full, so picking it is refused." />
```

## Whole objects

Options can be any type. OptionValue is the key each one posts as, and the handler gets the object back. With OnSearch, add FindValue to look a posted key up.

```razor
<EAutocomplete TValue="Plan" Name="plan" Label="Plan" Options="Plans" OptionValue="plan => plan.Code"
               OptionText="plan => plan.Name" OnChange="SavePlan" />
```

## Disabled

```razor
<EAutocomplete Name="locked" Label="Locked" Options="Countries" Value="@("Norway")" Disabled />
```

## EAutocomplete parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AllowCustomValue` | `bool` |  | Keeps typed text that matches no option as the value itself. Without it, leaving the field restores the last chosen option. Meant for string values. |
| `Classes` | `AutocompleteClasses` |  | Classes added to the theme's for this instance. |
| `FindValue` | `Func<string, Task<string>>` |  | With OnSearch and OptionValue: the value that has a key, since a server search leaves no list to look it up in. Return nothing for a key the user may not choose; the posted value is untrusted. |
| `MinSearchLength` | `int` | `1` | How many characters must be typed before OnSearch runs. |
| `OnSearch` | `EventCallback<AutocompleteSearch>` |  | Searches on the server as the user types: add matching options to the AutocompleteSearch. Requests are debounced and a newer search cancels an older one. |
| `OptionText` | `Func<string, string>` |  | The text shown for a value. Defaults to the value's display text (an enum's [Display] name, for example). |
| `OptionValue` | `Func<string, string>` |  | The key a value posts as, such as product => product.Sku, for values that are whole objects. It has to be unique among the options and stable between requests. The posted key binds the option that has it, or the current value. |
| `Options` | `IEnumerable<string>` |  | The options to choose from, filtered in the browser as the user types. Use either this or OnSearch. Unless AllowCustomValue is set, only these values and the current one are accepted when posted, so load them on action requests too. |
| `Placeholder` | `string` |  | Shown in the empty input. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<string>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `string` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<string>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<string>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
