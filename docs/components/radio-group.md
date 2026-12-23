# Radio group

A fieldset of native radios. Enums list their values on their own; anything else lists EOption children. Arrow keys move between options.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/radio-group) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/RadioGroupDemo.razor)

## In a form

The label becomes the legend. Options stack by default; Orientation lays them out in a row.

```razor
<EForm Model="Survey" OnValidSubmit="Submit">
    <ERadioGroup @bind-Value="Survey.Department" />
    <ERadioGroup @bind-Value="Survey.Rating" Orientation="EOrientation.Horizontal" Hint="5 is best.">
        @foreach (var score in Scores)
        {
            <EOption Value="score" />
        }
    </ERadioGroup>
    <ERadioGroup @bind-Value="Survey.Contact">
        <EOption Value="@("email")">Email</EOption>
        <EOption Value="@("phone")">Phone</EOption>
        <EOption Value="@("post")" Disabled>Post (no longer offered)</EOption>
    </ERadioGroup>
    <EButton Type="ButtonType.Submit">Send</EButton>
</EForm>
```

## Saving on change

Outside a form, OnChange saves the choice at once. Without JavaScript the group gets a Save button.

```razor
<ERadioGroup TValue="string" Name="shipping" Label="Shipping" Value="@("standard")" Orientation="EOrientation.Horizontal" OnChange="SaveShipping">
    <EOption Value="@("standard")">Standard</EOption>
    <EOption Value="@("express")">Express</EOption>
    <EOption Value="@("pickup")">Pick up</EOption>
</ERadioGroup>
```

## States and styling

```razor
<div class="demo-stack">
    <ERadioGroup TValue="Department" Label="Disabled" Value="Department.Support" Disabled />
    <ERadioGroup TValue="DayOfWeek?" Label="Extra classes and attributes" Class="demo-narrow" Required="true"
                 Classes="@(new RadioGroupClasses { Label = "demo-strong" })" data-analytics="weekday" />
</div>
```

## ERadioGroup parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The choices, as EOption elements. Without them, a group bound to an enum offers every value of the enum. Only offered values bind; anything else posted is rejected. |
| `Classes` | `RadioGroupClasses` |  | Extra classes per slot, added to the theme's. |
| `Orientation` | `EOrientation` | `EOrientation.Vertical` | Lays the options out in a column or a row. Arrow keys move between them either way. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<Department>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `Department` | `Department.Engineering` | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<Department>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<Department>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
