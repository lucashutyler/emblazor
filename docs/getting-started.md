# Getting started

This takes a new Blazor Web App to an editable grid and a validated form on static SSR pages.

## Requirements

- .NET 10 or later
- A Blazor Web App that renders statically, which is the default when no interactive render mode is set
- `app.UseAntiforgery()`, which the default template already has

## Install

```bash
dotnet new blazor --interactivity None -o MyApp
cd MyApp
dotnet add package Emblazor --prerelease
```

Register Emblazor and import its namespace:

```csharp
// Program.cs
builder.Services.AddRazorComponents();
builder.Services.AddEmblazor();
```

```razor
@* Components/_Imports.razor *@
@using Emblazor
```

That's all the setup. There's no script or style tag to add and no endpoint to map: assets load the first time an
Emblazor component renders on a page.

## A grid you can edit

The markup goes in `.razor`:

```razor
@page "/people"

<EGrid TItem="Person" Items="Store.People" ItemKey="p => p.Id" OnRowUpdated="SaveAsync">
    <EColumn Property="p => p.Name" Editable="true" Sortable="true" Filterable="true" />
    <EColumn Property="p => p.Email" Editable="true" />
</EGrid>
```

and the handlers in `.razor.cs`:

```csharp
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace MyApp.Components.Pages;

public partial class People
{
    [Inject] private PeopleStore Store { get; set; } = default!;

    private async Task SaveAsync(RowUpdate<Person> update)
    {
        var person = await Store.FindAsync((int)update.Key);
        if (update.ApplyTo(person))
        {
            await Store.SaveAsync(person);
        }
    }
}
```

`Person` and `PeopleStore` are yours. `Items` is an `IQueryable<Person>`: sorting and filtering happen in the browser
until you set `PageSize`, and in your query after that.

`ApplyTo` also checks the rules that need the whole object. When one fails, the cell shows the message, the item is
left as it was and `ApplyTo` returns false.

A generic component can't infer its type from a method group, so set `TItem` when the handler is one.

## A form

```razor
<EForm Model="Input" Name="signup" OnValidSubmit="SignUp">
    <ETextField @bind-Value="Input.Name" />
    <ETextField @bind-Value="Input.Email" Type="TextFieldType.Email" />
    <EButton Type="ButtonType.Submit">Sign up</EButton>
</EForm>
```

```csharp
private SignupInput Input { get; } = new();

private void SignUp(FormSubmission submission)
{
    if (Store.IsRegistered(Input.Email!))
    {
        submission.AddError(() => Input.Email, "That email is already registered.");
        return;
    }

    Store.Register(Input);
    Toasts.Success($"Welcome, {Input.Name}!");
}
```

`Toasts` is an injected [`EmblazorToasts`](toasts.md). Validation attributes on `SignupInput` become native browser
validation, and the server checks them again before calling `OnValidSubmit`.

## Next

- Read [Handlers run on a fresh request](fresh-requests.md) before writing more handlers.
- Protect actions with [`[Authorize]`](https://github.com/lucashutyler/emblazor#authorization) on the page.
- Pick a [theme](theming.md).
- Look up a component in the [reference](components/README.md), or copy from
  [`SampleProject`](https://github.com/lucashutyler/emblazor/tree/main/SampleProject).
