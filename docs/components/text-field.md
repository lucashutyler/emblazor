# Text field

Labelled text inputs and textareas with hints, adornments and validation. Outside a form, OnChange saves each change on the server.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/text-field) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/TextFieldDemo.razor)

## Types

```razor
<div class="demo-grid">
    <ETextField Name="text" Label="Text" Placeholder="Plain text" />
    <ETextField Name="email" Label="Email" Type="TextFieldType.Email" Placeholder="you@example.com" />
    <ETextField Name="password" Label="Password" Type="TextFieldType.Password" />
    <ETextField Name="search" Label="Search" Type="TextFieldType.Search" Placeholder="Search people" />
    <ETextField Name="tel" Label="Phone" Type="TextFieldType.Tel" />
    <ETextField Name="url" Label="Website" Type="TextFieldType.Url" Placeholder="https://" />
</div>
```

## Hints, adornments and states

```razor
<div class="demo-grid">
    <ETextField Name="handle" Label="Handle" Hint="Letters and numbers only.">
        <Prefix>@@</Prefix>
    </ETextField>
    <ETextField Name="domain" Label="Subdomain" Required>
        <Suffix>.example.com</Suffix>
    </ETextField>
    <ETextField Name="locked" Label="Disabled" Value="Can't touch this" Disabled />
    <ETextField Name="code" Label="Read-only" Value="INV-0042" ReadOnly />
    <ETextField Name="bio" Label="Bio" Multiline Rows="3" Placeholder="A line or two about you" />
</div>
```

## Autosave

A field outside a form with OnChange saves when you leave it. The handler can reject the value; the field shows the message and keeps what you typed. Try a nickname shorter than three characters.

```razor
<div class="demo-stack">
    <ETextField Name="nickname" Label="Nickname" Value="@Nickname" OnChange="SaveNickname" Hint="Saved as soon as you leave the field." />
</div>
```

## ETextField parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Classes` | `TextFieldClasses` |  | Classes added to the theme's for this instance. |
| `Multiline` | `bool` |  | Renders a textarea. |
| `Placeholder` | `string` |  | Shown in the empty input. |
| `Prefix` | `RenderFragment` |  | Content before the input, such as a currency sign. |
| `ReadOnly` | `bool` |  | Shows a value people can focus and copy but not change. The server ignores a posted value too. |
| `Rows` | `int` | `3` | How many lines tall a multiline field is. |
| `Suffix` | `RenderFragment` |  | Content after the input, such as a unit. |
| `Type` | `TextFieldType` | `TextFieldType.Text` | The kind of text, which decides the input type and the keyboard shown. |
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
