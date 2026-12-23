# Toasts

`EmblazorToasts` shows a notification from any server handler. `AddEmblazor()` registers it, so inject it and call it:

```csharp
[Inject] private EmblazorToasts Toasts { get; set; } = default!;

private async Task PublishAsync()
{
    await Releases.PublishAsync();
    Toasts.Success("v1.0.0 is live.", "Published");
}
```

`Info`, `Success`, `Warning` and `Error` each take a message and an optional title. `Show` takes the level as an
argument. Text is encoded, so it can include what a user typed.

## Where a toast appears

There's no component to place. The first Emblazor component on a page renders the region toasts appear in, with that
component's theme. A page with no Emblazor component shows none.

| The handler's request | How the toast arrives |
|---|---|
| An action posted by the runtime | In the action's JSON result, and shown without a reload |
| A plain request that renders the page | As HTML in that page |
| A request that redirects, including a form post without JavaScript | In a cookie that lasts one minute and is deleted by the page that shows it |

Nothing is kept on the server ([ADR 0005](decisions/0005-toasts-across-redirects.md)). A redirect carries at most the
last five toasts, and very long ones are cut short to fit in the cookie.

## Errors

A handler that rejects a change should say so where the change was made: `update.AddError` for a grid row,
`submission.AddError` for a form, `change.Reject` for a field and `action.Fail` for a row action. The person's input
is kept and the message appears beside it. Use `Toasts.Error` for what has no place on the page.

The [Toast demo](https://lucashutyler.github.io/emblazor/components/toast) shows each level.
