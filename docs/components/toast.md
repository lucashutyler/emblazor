# Toast

Notifications raised from any server handler through the EmblazorToasts service. They survive redirects and appear even without JavaScript.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/toast) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/ToastDemo.razor)

## Levels

Call Info, Success, Warning or Error on the injected EmblazorToasts service from any handler. The toast rides along with the action's response.

```razor
<div class="demo-row">
    <EButton Name="toast-info" Variant="ButtonVariant.Outline" OnClick="@(() => Toasts.Info("Your export is being prepared."))">Info</EButton>
    <EButton Name="toast-success" Variant="ButtonVariant.Outline" OnClick="@(() => Toasts.Success("Changes saved."))">Success</EButton>
    <EButton Name="toast-warning" Variant="ButtonVariant.Outline" OnClick="@(() => Toasts.Warning("Your trial ends in 3 days."))">Warning</EButton>
    <EButton Name="toast-error" Variant="ButtonVariant.Outline" OnClick="@(() => Toasts.Error("The payment provider is unavailable."))">Error</EButton>
</div>
```

## Titles and several at once

```razor
<EButton Name="toast-many" OnClick="Many">Deploy</EButton>
```

## Unexpected errors

When a handler throws, the runtime shows a generic error toast and the details stay in the server log.

```razor
<EButton Name="toast-throw" Variant="ButtonVariant.Danger" OnClick="Throw">Break something</EButton>
```
