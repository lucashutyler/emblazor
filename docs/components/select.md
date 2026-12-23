# Select

A native select. Enums list their values on their own; anything else lists EOption children. Only offered values bind, whatever is posted.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/select) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/SelectDemo.razor)

## In a form

An enum needs no options; its [Display] names are the labels. Data becomes options with a loop. A placeholder adds an empty first choice. Razor reads a bare Value as code, so string values are written as Value="@("air")".

```razor
<EForm Model="Assignment" OnValidSubmit="Assign">
    <ESelect @bind-Value="Assignment.Department" />
    <ESelect @bind-Value="Assignment.ManagerId" Placeholder="No manager">
        @foreach (var person in People.Query().OrderBy(p => p.Name).Take(8))
        {
            <EOption Value="person.Id">@person.Name</EOption>
        }
    </ESelect>
    <ESelect @bind-Value="Assignment.Laptop" Placeholder="Choose a laptop" Hint="IT sets it up on your first day.">
        <EOption Value="@("air")">13-inch</EOption>
        <EOption Value="@("pro")">15-inch</EOption>
        <EOption Value="@("max")" Disabled>17-inch (out of stock)</EOption>
    </ESelect>
    <EButton Type="ButtonType.Submit">Assign</EButton>
</EForm>
```

## Saving on change

Outside a form, OnChange saves the choice at once. Here the server refuses People Ops; the field shows why and keeps the choice.

```razor
<ESelect TValue="Department" Name="team" Label="Team" Value="Department.Design" OnChange="SaveTeam" />
```

## States and styling

```razor
<div class="demo-stack">
    <ESelect TValue="Department" Label="Disabled" Value="Department.Sales" Disabled />
    <ESelect TValue="DayOfWeek?" Label="Required" Required="true" Placeholder="Pick a day" />
    <ESelect TValue="int" Label="Extra classes and attributes" Class="demo-narrow"
             Classes="@(new SelectClasses { Input = "demo-mono" })" aria-description="Numbers without text show their value.">
        <EOption Value="1" />
        <EOption Value="2" />
        <EOption Value="3" />
    </ESelect>
</div>
```

## ESelect parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The choices, as EOption elements. Without them, a select bound to an enum offers every value of the enum. Only offered values bind; anything else posted is rejected. |
| `Classes` | `SelectClasses` |  | Extra classes per slot, added to the theme's. |
| `Placeholder` | `string` |  | Text for an empty first option, which binds null (or "" for strings). Required selects reject it. |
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

## EOption parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Value` (required) | `string` |  | The value this option binds when chosen. |
| `ChildContent` | `RenderFragment` |  | The option's text. Defaults to the value's display text, e.g. an enum's [Display(Name)]. |
| `Disabled` | `bool` |  | Shows the option but doesn't let people choose it. A posted disabled option is rejected. |
