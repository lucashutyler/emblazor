# Date and time fields

EDateField, EDateTimeField and ETimeField use the browser's own pickers and post ISO values, which the server binds and validates.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/date-and-time-fields) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/DateFieldDemo.razor)

## In a form

Dates bind to DateOnly, DateTime or DateTimeOffset; times to TimeOnly or TimeSpan. [Range] and [Required] become native constraints.

```razor
<EForm Model="Trip" OnValidSubmit="Book">
    <EDateField @bind-Value="Trip.CheckIn" Hint="Bookings open for 2026 and 2027." />
    <EDateTimeField @bind-Value="Trip.Arrival" Min="new DateTime(2026, 1, 1, 6, 0, 0)" />
    <ETimeField @bind-Value="Trip.WakeUp" Min="new TimeOnly(5, 0)" Max="new TimeOnly(11, 0)" />
    <EButton Type="ButtonType.Submit">Book</EButton>
</EForm>
```

## Saving on change

Outside a form, OnChange saves each change on the server.

```razor
<div class="demo-stack">
    <EDateField TValue="DateOnly" Name="due" Label="Due date" Value="new DateOnly(2026, 12, 18)"
                Min="new DateOnly(2026, 12, 1)" Max="new DateOnly(2026, 12, 31)" OnChange="SaveDue" />
    <EDateTimeField TValue="DateTimeOffset?" Name="publish" Label="Publish at" OnChange="SavePublish" />
    <ETimeField TValue="TimeSpan" Name="quiet" Label="Quiet hours start" Value="new TimeSpan(22, 0, 0)" OnChange="SaveQuiet" />
</div>
```

## States and styling

```razor
<div class="demo-stack">
    <EDateField TValue="DateTime" Label="Disabled" Value="new DateTime(2026, 3, 14)" Disabled />
    <EDateField TValue="DateOnly" Label="Read-only" Value="new DateOnly(2026, 3, 14)" ReadOnly />
    <ETimeField TValue="TimeOnly?" Label="Required" Required="true" />
    <EDateField TValue="DateOnly?" Label="Extra classes and attributes" Class="demo-narrow"
                Classes="@(new DateFieldClasses { Label = "demo-strong" })" autocomplete="bday" />
</div>
```

## EDateField parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Max` | `DateOnly?` |  | The latest date people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Min` | `DateOnly?` |  | The earliest date people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Classes` | `DateFieldClasses` |  | Extra classes per slot, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<DateOnly>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `ReadOnly` | `bool` |  | Shows a value people can focus and copy but not change. The server ignores a posted value too. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `DateOnly` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<DateOnly>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<DateOnly>>` |  | Set by @bind-Value. It names the field, for its label and validation. |

## EDateTimeField parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Max` | `DateTime?` |  | The latest date and time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Min` | `DateTime?` |  | The earliest date and time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Classes` | `DateFieldClasses` |  | Extra classes per slot, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<DateTime>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `ReadOnly` | `bool` |  | Shows a value people can focus and copy but not change. The server ignores a posted value too. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `DateTime` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<DateTime>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<DateTime>>` |  | Set by @bind-Value. It names the field, for its label and validation. |

## ETimeField parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Max` | `TimeOnly?` |  | The latest time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Min` | `TimeOnly?` |  | The earliest time people can pick. Checked on the server too. Replaces [Range]'s in the browser; the server checks both. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
| `Classes` | `DateFieldClasses` |  | Extra classes per slot, added to the theme's. |
| `Disabled` | `bool` |  | Disables the field, which also keeps it from saving. |
| `Hint` | `string` |  | Help text shown under the field. |
| `Label` | `string` |  | Defaults to the property's [Display(Name)] or [DisplayName], else its name split into words. |
| `Name` | `string` |  | The input's name. Defaults to the bound expression, e.g. Input.Email. |
| `OnChange` | `EventCallback<ValueChange<TimeOnly>>` |  | For a field outside a form: saves the value on the server as soon as it changes. Without JavaScript, the field gets a Save button instead. |
| `ReadOnly` | `bool` |  | Shows a value people can focus and copy but not change. The server ignores a posted value too. |
| `Required` | `bool?` |  | Overrides whether the field is required; by default [Required] decides. Required="true" is also checked on the server, as [Required] is. false doesn't lift the server's [Required] check. |
| `Value` | `TimeOnly` |  | The field's value. Use @bind-Value inside a form so the field can find its property. |
| `ValueChanged` | `EventCallback<TimeOnly>` |  | Set by @bind-Value. |
| `ValueExpression` | `Expression<Func<TimeOnly>>` |  | Set by @bind-Value. It names the field, for its label and validation. |
