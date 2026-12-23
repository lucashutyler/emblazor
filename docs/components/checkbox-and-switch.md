# Checkbox and switch

Native checkboxes, and a switch drawn from one. Unchecked boxes post a hidden false, so binding is right with or without JavaScript.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/checkbox-and-switch) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/CheckboxDemo.razor)

## In a form

ECheckbox binds bool or bool?; ESwitch binds bool. Required="true" means the box must be checked; pair it with a [Range] so the server agrees.

```razor
<EForm Model="Preferences" OnValidSubmit="Save">
    <ECheckbox @bind-Value="Preferences.Newsletter" Hint="One email a month." />
    <ECheckbox @bind-Value="Preferences.Beta" />
    <ESwitch @bind-Value="Preferences.Compact" />
    <ECheckbox @bind-Value="Preferences.Terms" Required="true" />
    <EButton Type="ButtonType.Submit">Save preferences</EButton>
</EForm>
```

## Saving on change

Outside a form, OnChange saves each flip on the server. Without JavaScript the field gets a Save button.

```razor
<div class="demo-stack">
    <ESwitch Name="notifications" Label="Email notifications" Value="true" OnChange="SaveNotifications" />
    <ECheckbox TValue="bool" Name="digest" Label="Weekly digest" Hint="Saved as soon as you tick it." OnChange="SaveDigest" />
</div>
```

## States and styling

```razor
<div class="demo-stack">
    <ECheckbox TValue="bool" Label="Disabled and checked" Value="true" Disabled />
    <ESwitch Label="Disabled switch" Disabled />
    <ECheckbox TValue="bool?" Label="Extra classes and attributes" Class="demo-narrow"
               Classes="@(new CheckboxClasses { Label = "demo-strong" })" title="A native tooltip" />
    <ESwitch Label="Styled switch" Classes="@(new SwitchClasses { Track = "demo-wide" })" />
</div>
```

## ECheckbox parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Classes` | `CheckboxClasses` |  | Extra classes per slot, added to the theme's. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<bool>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `bool` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<bool>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<bool>>` |  | Set by @bind-Value. It names the field, for its label and validation. |

## ESwitch parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Classes` | `SwitchClasses` |  | Extra classes per slot, added to the theme's. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<bool>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `bool` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<bool>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<bool>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
