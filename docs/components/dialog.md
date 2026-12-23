# Dialog

Native <dialog> modals opened by buttons with no script of your own. Forms inside close the dialog when they succeed and keep it open on errors.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/dialog) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/DialogDemo.razor)

## Basic dialog

OpenDialog on an EButton opens the dialog with an invoker command. Escape, the close button or a click on the backdrop closes it.

```razor
<EButton OpenDialog="terms" Variant="ButtonVariant.Outline">Read the terms</EButton>
<EDialog Name="terms" Title="Terms of service" Description="Last updated December 2026.">
    <p>Be kind, ship small changes, and write tests for them.</p>
</EDialog>
```

## With a form

An EForm inside closes the dialog after a successful submit (CloseOnSubmit). Server-side errors keep it open with the messages in place.

```razor
<EButton OpenDialog="invite">Invite a teammate</EButton>
<EDialog Name="invite" Title="Invite a teammate">
    <ChildContent>
        <EForm Model="Invite" Name="invite-form" OnValidSubmit="SendInvite" ResetOnSuccess>
            <div class="demo-stack">
                <ETextField @bind-Value="Invite.Email" Type="TextFieldType.Email" Hint="Try someone@blocked.example." />
                <div class="demo-row">
                    <EButton Type="ButtonType.Submit">Send invite</EButton>
                </div>
            </div>
        </EForm>
    </ChildContent>
</EDialog>
```

## Footer, custom title and no dismiss

Setting Dismissible to false hides the close button and ignores Escape and backdrop clicks, so the footer buttons are the only way out. Cancelling is a plain form with method=dialog, which the browser handles, and publishing is an EForm, which closes the dialog when it succeeds.

```razor
<EButton OpenDialog="publish" Variant="ButtonVariant.Danger">Publish release</EButton>
<EDialog Name="publish" Dismissible="false" Classes="@(new DialogClasses { Panel = "demo-dialog-narrow" })">
    <TitleContent>Publish <code>v1.0.0</code>?</TitleContent>
    <ChildContent>
        <p>Everyone watching the repository will be notified.</p>
    </ChildContent>
    <Footer>
        <form method="dialog">
            <EButton Type="ButtonType.Submit" Variant="ButtonVariant.Outline">Not yet</EButton>
        </form>
        <EForm Model="Release" Name="publish-form" OnValidSubmit="Publish">
            <EButton Type="ButtonType.Submit" Variant="ButtonVariant.Danger">Publish</EButton>
        </EForm>
    </Footer>
</EDialog>
```

## Open on load

Open renders the dialog already open, for example to show the result of a plain form post.

```razor
<EButton Href="/components/dialog?welcome=1" Variant="ButtonVariant.Outline">Reload with the dialog open</EButton>
<EDialog Name="welcome" Title="Welcome back" Open="ShowWelcome">
    <p>This dialog was open in the HTML the server sent.</p>
</EDialog>
```

## EDialog parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Name` (required) | `string` |  | Identifies the dialog. Buttons open it with OpenDialog="name". The &lt;dialog>'s id comes from it, so an id you pass goes on the panel inside. |
| `ChildContent` | `RenderFragment` |  | The dialog's body. |
| `Classes` | `DialogClasses` |  | Classes added to the theme's for this instance. |
| `CloseOnSubmit` | `bool` | `true` | Closes the dialog when an EForm inside it submits successfully. |
| `Description` | `string` |  | A line of supporting text under the heading. |
| `Dismissible` | `bool` | `true` | Shows a close button and lets Escape and a backdrop click close the dialog. |
| `Footer` | `RenderFragment` |  | Content at the bottom of the dialog, usually its buttons. |
| `Open` | `bool` |  | Renders the dialog already open, e.g. after a server-side validation failure. |
| `Title` | `string` |  | The dialog's heading, which also names it for assistive technology. |
| `TitleContent` | `RenderFragment` |  | Markup for the heading, in place of Title. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
