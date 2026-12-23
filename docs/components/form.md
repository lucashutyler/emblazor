# Form

Data-annotation validation in the browser and on the server, server-side errors on the right field, and toasts, from one OnValidSubmit handler.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/form) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/FormDemo.razor)

## Validation and server errors

Constraints from [Required], [StringLength] and [EmailAddress] become native validation attributes. The server validates again and the handler can add its own errors. Try taken@example.com.

```razor
<EForm Model="Signup" Name="signup" OnValidSubmit="SignUpAsync">
    <div class="demo-stack">
        <ETextField @bind-Value="Signup.Name" />
        <ETextField @bind-Value="Signup.Email" Type="TextFieldType.Email" />
        <ETextField @bind-Value="Signup.Password" Type="TextFieldType.Password" Hint="At least 8 characters." />
        <div class="demo-row">
            <EButton Type="ButtonType.Submit">Create account</EButton>
        </div>
    </div>
</EForm>
```

## Reset on success

ResetOnSuccess clears the fields after a successful submit, ready for the next entry.

```razor
<EForm Model="Feedback" Name="feedback" OnValidSubmit="SendFeedback" ResetOnSuccess>
    <div class="demo-stack">
        <ETextField @bind-Value="Feedback.Message" Multiline Rows="4" Placeholder="What should we build next?" />
        <div class="demo-row">
            <EButton Type="ButtonType.Submit">Send feedback</EButton>
        </div>
    </div>
</EForm>
```

## Form-level errors

AddError without a field shows a message for the whole form.

```razor
<EForm Model="Transfer" Name="transfer" OnValidSubmit="Move"
       Classes="@(new FormClasses { Root = "demo-form-boxed" })">
    <div class="demo-stack">
        <ETextField @bind-Value="Transfer.From" />
        <ETextField @bind-Value="Transfer.To" />
        <div class="demo-row">
            <EButton Type="ButtonType.Submit">Move project</EButton>
        </div>
    </div>
</EForm>
```

## EForm parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Model` (required) | `object` |  | The object the fields edit. On submit, posted values are bound onto it before validation. |
| `ChildContent` | `RenderFragment` |  | The form's fields and buttons. |
| `Classes` | `FormClasses` |  | Classes added to the theme's for this instance. |
| `Name` | `string` |  | Identifies the form on the page. Required when the page has more than one EForm. |
| `OnValidSubmit` | `EventCallback<FormSubmission>` |  | Runs on the server after the posted values bind and validate. Add errors to the submission to reject it. |
| `ResetOnSuccess` | `bool` |  | Clears the fields after a successful background submit, e.g. for "add another" forms. Without JavaScript, the redirect after a valid submit always shows the fields as the model then has them. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
