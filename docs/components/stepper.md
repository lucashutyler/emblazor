# Stepper

A step indicator for multi-step flows. The current step lives in the URL, so Back and Next are links and the browser's back button works.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/stepper) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/StepperDemo.razor)

## Wizard

Linear steppers only link to steps already passed. Finish goes to FinishHref.

```razor
<EStepper Name="setup" Linear FinishHref="/components/stepper">
    <EStep Title="Install" Description="Add the package">
        <p>Add the <code>Emblazor</code> package to a Blazor app that renders on the server.</p>
    </EStep>
    <EStep Title="Register" Description="One line">
        <p>Call <code>builder.Services.AddEmblazor()</code> in <code>Program.cs</code>.</p>
    </EStep>
    <EStep Title="Build" Description="Use the components">
        <p>Import the <code>Emblazor</code> namespace and put components on a page. There's nothing else to wire up.</p>
    </EStep>
</EStepper>
```

## Free navigation

Without Linear, every step in the indicator is a link. Name steps to get readable URLs.

```razor
<EStepper Name="tour">
    <EStep Title="Grid" Name="grid">
        <p>Inline editing, sorting, filtering and paging, with every change saved through a small server action.</p>
    </EStep>
    <EStep Title="Forms" Name="forms">
        <p>Fields bind and validate on the server, and errors appear in place without a page reload.</p>
    </EStep>
    <EStep Title="Charts" Name="charts">
        <p>Bar, line, area and pie charts drawn as SVG on the server, with a data table for screen readers.</p>
    </EStep>
</EStepper>
```

## Multi-step form

Each step is an EForm. Next submits it, and a valid submit moves on with the answers in Data, which travels encrypted in the URL. Finish validates them all again, then starts over with a toast.

```razor
<EStepper Name="hire" Linear Data="_hire">
    <EStep Title="Profile" Name="profile" Form="hire-profile">
        <EForm Model="_hire.Profile" Name="hire-profile">
            <ETextField @bind-Value="_hire.Profile.Name" />
            <ETextField @bind-Value="_hire.Profile.Email" Type="TextFieldType.Email" />
        </EForm>
    </EStep>
    <EStep Title="Role" Name="role" Form="hire-role">
        <EForm Model="_hire.Role" Name="hire-role">
            <ETextField @bind-Value="_hire.Role.Title" />
            <ETextField @bind-Value="_hire.Role.Team" />
        </EForm>
    </EStep>
    <EStep Title="Confirm" Name="confirm" Form="hire-confirm">
        <EForm Model="_confirm" Name="hire-confirm" OnValidSubmit="Finish">
            <dl class="demo-summary">
                <dt>Full name</dt><dd>@_hire.Profile.Name</dd>
                <dt>Email</dt><dd>@_hire.Profile.Email</dd>
                <dt>Job title</dt><dd>@_hire.Role.Title</dd>
                <dt>Team</dt><dd>@_hire.Role.Team</dd>
            </dl>
            <ETextField @bind-Value="_confirm.Note" Multiline />
        </EForm>
    </EStep>
</EStepper>
```

## EStepper parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The EStep children. |
| `Classes` | `StepperClasses` |  | Classes added to the theme's, per slot. |
| `Data` | `object` |  | An object that holds what the steps collect, such as one with a property per step's EForm model. A valid submit of a step's Form moves to the next step, unless OnValidSubmit navigated or added an error, and the object goes along: encrypted, in the URL (?{Name}.data=), for this user and page. The server keeps nothing. Its public properties with public setters are restored before the steps render, so read them through this object rather than keeping references to its parts. Anyone can skip to a later step by URL, so validate everything where it's used. Don't put passwords or large values here: a URL has limited room. |
| `FinishHref` | `string` |  | Where Finish goes on the last step when that step has no Form. Without either, the last step shows no Finish button. |
| `Linear` | `bool` |  | Only steps before the current one can be visited from the indicator. The URL still decides the step, so validate the data earlier steps collected where it's used. |
| `Name` | `string` |  | Identifies the stepper on the page and prefixes its URL state. Required when a page has more than one stepper. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EStep parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Title` (required) | `string` |  | The step's name in the indicator. |
| `ChildContent` | `RenderFragment` |  | The step's content, shown while it's the current step. |
| `Description` | `string` |  | A short line under the title in the indicator. |
| `Form` | `string` |  | The Name of an EForm in this step. Next (or Finish, on the last step) then submits that form, and its OnValidSubmit moves on, usually by navigating to the next step. With Data, the stepper does that itself. |
| `Name` | `string` |  | The step's value in the URL, e.g. account. Defaults to its position, starting at 1. |
