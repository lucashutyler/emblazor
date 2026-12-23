# Number field

A number input for any numeric type, with steps, bounds and adornments. It binds and validates inside an EForm, or saves itself on change.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/number-field) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/NumericFieldDemo.razor)

## In a form

With @bind-Value the name, label and [Range] bounds come from the property. Whole numbers step by 1, decimals by any amount.

```razor
<EForm Model="Order" OnValidSubmit="Place">
    <ENumericField @bind-Value="Order.Quantity" Hint="Between 1 and 99." />
    <ENumericField @bind-Value="Order.UnitPrice" Step="0.01" Placeholder="0.00">
        <Prefix>$</Prefix>
    </ENumericField>
    <ENumericField @bind-Value="Order.Weight" Min="0" Max="500" Step="0.5">
        <Suffix>kg</Suffix>
    </ENumericField>
    <EButton Type="ButtonType.Submit">Place order</EButton>
</EForm>
```

## Saving on change

Outside a form, OnChange saves the value on the server as soon as it changes. Without JavaScript the field gets a Save button.

```razor
<ENumericField TValue="int" Name="threshold" Label="Alert threshold" Value="80" Min="0" Max="100" Step="5" OnChange="SaveThreshold">
    <Suffix>%</Suffix>
</ENumericField>
```

## States and styling

```razor
<div class="demo-stack">
    <ENumericField TValue="double?" Label="Disabled" Value="3.5" Disabled />
    <ENumericField TValue="int" Label="Read-only" Value="42" ReadOnly />
    <ENumericField TValue="long?" Label="Required" Required="true" Placeholder="Enter a number" />
    <ENumericField TValue="int" Label="Extra classes and attributes" Class="demo-narrow"
                   Classes="@(new NumericFieldClasses { Input = "demo-mono" })" inputmode="numeric" />
</div>
```

## ENumericField parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Classes` | `NumericFieldClasses` |  | Extra classes per slot, added to the theme's. |
| `Max` | `double?` |  | The largest value accepted, in the browser and on the server. Replaces [Range]'s in the browser; the server checks both. |
| `Min` | `double?` |  | The smallest value accepted, in the browser and on the server. Replaces [Range]'s in the browser; the server checks both. |
| `Placeholder` | `string` |  | Text shown while the field is empty. |
| `Prefix` | `RenderFragment` |  | Content before the input, such as a currency symbol. |
| `ReadOnly` | `bool` |  | Shows a value people can focus and copy but not change. The server ignores a posted value too. |
| `Step` | `double?` |  | The granularity people can enter, counted from the minimum or else from the current value, as the native input counts it. Defaults to 1 for whole-number types and to any for decimals. Checked on the server too. |
| `Suffix` | `RenderFragment` |  | Content after the input, such as a unit. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<int>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `int` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<int>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<int>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
