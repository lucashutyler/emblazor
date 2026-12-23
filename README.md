# Emblazor

**Interactive-feeling Blazor components for static server-side rendering. No SignalR circuit, no WebAssembly payload, no endpoints to wire up.**

[![CI](https://github.com/lucashutyler/emblazor/actions/workflows/ci.yml/badge.svg)](https://github.com/lucashutyler/emblazor/actions/workflows/ci.yml)

**[Try the live gallery →](https://lucashutyler.github.io/emblazor/)** in the [Default](https://lucashutyler.github.io/emblazor/), [Bootstrap](https://lucashutyler.github.io/emblazor/bootstrap/),
[Tailwind](https://lucashutyler.github.io/emblazor/tailwind/) or [shadcn](https://lucashutyler.github.io/emblazor/shadcn/) theme, light or dark.

[![The same Emblazor grid in the Default, Bootstrap, Tailwind and shadcn themes, mid-edit and sorted](https://raw.githubusercontent.com/lucashutyler/emblazor/main/docs/images/themes.png)](https://lucashutyler.github.io/emblazor/)

The live gallery is a static copy on GitHub Pages. Everything that runs in the browser works there, and edits stick
until you reload, but nothing is saved, and searching and submitting need a server.
To try everything, and to edit the demos and see what changes,
[open it in a Codespace](https://codespaces.new/lucashutyler/emblazor?quickstart=1) (needs a GitHub account and uses
your Codespaces allowance) or [run it locally](https://github.com/lucashutyler/emblazor#run-the-gallery-locally).

Install the package, put a component on a static SSR page, and it works:

```razor
@page "/people"

<EGrid TItem="Person" Items="people" ItemKey="p => p.Id" OnRowUpdated="SaveAsync">
    <EColumn Title="Name" Property="p => p.Name" Editable="true" Sortable="true" Filterable="true" />
    <EColumn Title="Status" Property="p => p.Status" Editable="true" />
    <EColumn Title="Hired" Property="p => p.Hired" Format="yyyy-MM-dd" Sortable="true" />
</EGrid>

@code {
    private IQueryable<Person> people => db.People;

    private async Task SaveAsync(RowUpdate<Person> update)
    {
        var person = await db.People.FindAsync(update.Key);
        update.ApplyTo(person!);
        await db.SaveChangesAsync();
    }
}
```

No `@rendermode`. No circuit. No API controller. No JavaScript to write.

`ApplyTo` also checks the rules that need the whole object ([Compare], rules on the class and `IValidatableObject`). When one fails, the cell shows the message, the item is left as it was and `ApplyTo` returns false. `OriginalValues` holds what the edited cells showed before, for noticing that someone else changed the row.

## What's in the box

| | |
|---|---|
| **Data** | [Grid](https://lucashutyler.github.io/emblazor/components/grid) with inline editing, sorting, filtering, paging, row actions and export · [Chart](https://lucashutyler.github.io/emblazor/components/chart) · [Tree view](https://lucashutyler.github.io/emblazor/components/tree-view) · [Chip](https://lucashutyler.github.io/emblazor/components/chip) |
| **Documents** | [Spreadsheet](https://lucashutyler.github.io/emblazor/components/spreadsheet) with formulas and millions of rows · [Document editor](https://lucashutyler.github.io/emblazor/components/document-editor) · [Presentation](https://lucashutyler.github.io/emblazor/components/presentation), all saving as they're edited, by several people at once |
| **Forms** | [Form](https://lucashutyler.github.io/emblazor/components/form) · [Text field](https://lucashutyler.github.io/emblazor/components/text-field) · [Number field](https://lucashutyler.github.io/emblazor/components/number-field) · [Date and time fields](https://lucashutyler.github.io/emblazor/components/date-and-time-fields) · [Select](https://lucashutyler.github.io/emblazor/components/select) · [Autocomplete](https://lucashutyler.github.io/emblazor/components/autocomplete) · [Checkbox and switch](https://lucashutyler.github.io/emblazor/components/checkbox-and-switch) · [Radio group](https://lucashutyler.github.io/emblazor/components/radio-group) · [File upload](https://lucashutyler.github.io/emblazor/components/file-upload) · [Button](https://lucashutyler.github.io/emblazor/components/button) |
| **Overlays and feedback** | [Dialog](https://lucashutyler.github.io/emblazor/components/dialog) · [Menu](https://lucashutyler.github.io/emblazor/components/menu) · [Tooltip](https://lucashutyler.github.io/emblazor/components/tooltip) · [Toast](https://lucashutyler.github.io/emblazor/components/toast) · [Alert](https://lucashutyler.github.io/emblazor/components/alert) · [Badge](https://lucashutyler.github.io/emblazor/components/badge) · [Progress](https://lucashutyler.github.io/emblazor/components/progress) · [Spinner](https://lucashutyler.github.io/emblazor/components/spinner) |
| **Layout and navigation** | [App shell](https://lucashutyler.github.io/emblazor/components/app-shell) · [Nav menu](https://lucashutyler.github.io/emblazor/components/nav-menu) · [Tabs](https://lucashutyler.github.io/emblazor/components/tabs) · [Accordion](https://lucashutyler.github.io/emblazor/components/accordion) · [Card](https://lucashutyler.github.io/emblazor/components/card) · [Breadcrumbs](https://lucashutyler.github.io/emblazor/components/breadcrumbs) · [Pagination and region](https://lucashutyler.github.io/emblazor/components/pagination) · [Stepper](https://lucashutyler.github.io/emblazor/components/stepper) |

Every component renders accessible HTML that works before JavaScript loads, and ships with four themes (Default,
Bootstrap, Tailwind and shadcn), each in light and dark. [Accessibility](https://github.com/lucashutyler/emblazor/blob/main/docs/accessibility.md) lists what each does
for keyboard and screen-reader users.

## Why

Blazor Interactive Server is productive, but every user holds a live SignalR circuit with state in server memory. That causes recurring problems in line-of-business apps:

- **Deploys disconnect users.** Publishing during the day drops circuits. Blue/green deploys need circuit persistence, distributed caches and drain logic.
- **Scaling is stateful.** Sticky sessions, memory per user, and reconnect UI.
- **Most screens don't need it.** Lists, searches, detail views and simple edits are request/response work.

Static SSR solves all of that: every request stands alone, and a deploy is just a load balancer switch. But the major component libraries require an interactive render mode, so static SSR pages get plain HTML forms.

Emblazor fills that gap. The components feel interactive (inline editing, sorting, filtering, autocomplete, dialogs) and every server interaction is an ordinary HTTP request.

## Getting started

> Emblazor is pre-release. The API will change.

```bash
dotnet add package Emblazor
```

```csharp
// Program.cs
builder.Services.AddRazorComponents();
builder.Services.AddEmblazor();
```

```razor
@* _Imports.razor *@
@using Emblazor
```

That's it. Scripts and styles load automatically the first time an Emblazor component renders on a page. The
[documentation](https://github.com/lucashutyler/emblazor/blob/main/docs/README.md) has a longer getting-started
guide and a reference for every component.

A form looks like any Blazor form. Validation attributes become native browser validation, the server validates
again, and your handler can add its own errors:

```razor
<EForm Model="Input" Name="signup" OnValidSubmit="SignUpAsync">
    <ETextField @bind-Value="Input.Name" />
    <ETextField @bind-Value="Input.Email" Type="TextFieldType.Email" />
    <EButton Type="ButtonType.Submit">Sign up</EButton>
</EForm>

@code {
    private SignupInput Input { get; } = new();

    private async Task SignUpAsync(FormSubmission submission)
    {
        if (await users.ExistsAsync(Input.Email!))
        {
            submission.AddError(() => Input.Email, "That email is already registered.");
            return;
        }

        await users.CreateAsync(Input.Name!, Input.Email!);
        toasts.Success($"Welcome, {Input.Name}!");
    }
}
```

`toasts` is an injected [`EmblazorToasts`](https://github.com/lucashutyler/emblazor/blob/main/docs/toasts.md), which
shows a notification from any handler.

> **Generic components and method-group handlers.** Razor can't infer a generic component's type through a
> method group such as `OnRowUpdated="SaveAsync"`, so set it explicitly: `<EGrid TItem="Person" ...>`.

### Documents people edit together

`ESpreadsheet`, `EDocumentEditor` and `EPresentation` save as they're edited and show other people's changes within a
few seconds, still over ordinary posts to the page. You store one value, and the component sends only what changed:

```razor
<EDocumentEditor DocumentId="@Id" EditorName="@User.Name" DocumentProvider="OpenAsync" OnSave="SaveAsync" />

@code {
    private async Task<TextDocument> OpenAsync(CancellationToken cancellationToken) =>
        TextDocument.Load((await db.Proposals.FindAsync([Id], cancellationToken))!.Content);

    private async Task SaveAsync(TextDocumentChanges changes)
    {
        var proposal = await db.Proposals.FindAsync(Id);
        var document = TextDocument.Load(proposal!.Content);
        if (changes.ApplyTo(document))
        {
            proposal.Content = document.ToArray();
            proposal.Revision = document.Revision; // a concurrency token
            await db.SaveChangesAsync();
        }
    }
}
```

- **Two people in one place.** A cell, paragraph or slide element belongs to whoever is editing it until they leave it.
  Elsewhere the last save wins.
- **A lost connection** is shown at once, and editing pauses until it's back, so little can be lost.
- **Make `Revision` a concurrency token,** so that two saves at the same moment can't overwrite each other.
- **Large spreadsheets** implement `IWorkbookStore` over your database, so only the rows near the view are read. The
  sample's [`LedgerStore`](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Data/LedgerStore.cs) is a complete one with a million rows.
- **Files** can be chosen or dropped. The spreadsheet opens CSV and exports CSV and its own format, the document opens
  Markdown, HTML and plain text and exports Markdown, and the presentation exports and reopens its own format. Columns
  and text beyond what a sheet can hold are left out, and the person is told. Excel, Word and PowerPoint files can't be
  opened, but what's copied from those programs can be pasted.

The [performance budgets](https://github.com/lucashutyler/emblazor/blob/main/docs/performance.md) say how large documents can be, and
[ADR 0012](https://github.com/lucashutyler/emblazor/blob/main/docs/decisions/0012-advanced-tools.md) and [ADR 0013](https://github.com/lucashutyler/emblazor/blob/main/docs/decisions/0013-live-save-protocol.md) how it works.

### The one rule consumers need to know

> **Event handlers run on a fresh request.** Your component is constructed again for every interaction. Load what you need from the request (a key, route values, the query string), not from fields set during an earlier render.

```csharp
// ✅ Works: everything comes from the request
private async Task SaveAsync(RowUpdate<Person> update)
{
    var person = await db.People.FindAsync(update.Key);
    update.ApplyTo(person!);
    await db.SaveChangesAsync();
}

// ❌ Doesn't work: selectedPerson was set by an earlier request, whose component no longer exists
private void Select(RowAction<Person> action) => selectedPerson = db.People.Find(action.Key)!;

private async Task SaveAsync(RowUpdate<Person> update)
{
    update.ApplyTo(selectedPerson);
    await db.SaveChangesAsync();
}
```

Bundled Roslyn analyzers report the mistakes that would otherwise only show when someone uses the component:

| Rule | Warns when | Doesn't see |
|---|---|---|
| [**EMB0001**](https://github.com/lucashutyler/emblazor/blob/main/docs/analyzers/EMB0001.md) | A handler or data provider reads state that its request doesn't rebuild, like `selectedPerson` above: a field or property that another handler assigns, a collection that another handler adds to or removes from, or a counter the handler increments. It follows the methods and properties the handler calls, including inherited ones. | State touched directly by a lambda in markup (`OnClick="@(() => count++)"`), base classes from other projects, and state reached through another object (`model.Tags.Add(...)`). Anything `OnInitialized` or `OnParametersSet` sets counts as rebuilt. |
| [**EMB0002**](https://github.com/lucashutyler/emblazor/blob/main/docs/analyzers/EMB0002.md) | A component with `@rendermode` hands Emblazor a handler or data provider. Server actions need static SSR. | A render mode set by a parent, or for the whole app in `App.razor`. |

If EMB0001 is wrong about a value, suppress it with `#pragma warning disable EMB0001` and say why the value is there on every request. Mistakes that already fail when the page first renders, with a message saying what to fix (a grid without `ItemKey`, two unnamed buttons), have no analyzer.

The page's HTML is thrown away on an action request, so its own queries for that HTML can be skipped:

```razor
@inject EmblazorPageRequest PageRequest

@code {
    private IReadOnlyList<Order> recent = [];

    protected override async Task OnInitializedAsync()
    {
        if (!PageRequest.IsAction)
        {
            recent = await db.Orders.OrderByDescending(o => o.PlacedOn).Take(10).ToListAsync();
        }
    }
}
```

Skip only what's displayed. The components that have handlers must still render, so don't let skipped data decide whether they do, and keep loading whatever a handler or an `EForm`'s `Model` needs. Components such as `EGrid` already don't enumerate their data on an action request.

### Authorization

An action is a POST to the page, so the page's authorization applies to it with nothing extra to set up.

```razor
@page "/orders"
@attribute [Authorize(Roles = "editor")]
```

Someone who isn't signed in, or lacks the role, can't run any handler on that page, with or without JavaScript. With cookie authentication the browser is sent to the sign-in or access-denied page, as it would be on a visit; a scheme that answers 401 or 403 shows the action as failed. Emblazor adds no authorization system of its own.

Three things remain yours:

- **Which records.** `[Authorize]` says who may use the page, not which rows they may change. Posted keys and values are untrusted, so check in the handler that this user may act on `update.Key`.
- **Who sees which controls.** A handler is only reachable while its component renders for the current user. A button inside `@if (isAdmin)` or `<AuthorizeView Roles="admin">` can't be posted to by anyone else, and a `Disabled` control refuses its action. Hiding a control with CSS does neither.
- **Lapsed sign-ins.** The handler runs on a fresh request, so it sees the user as they are now, not as they were when the page loaded.

### Server actions inside grid and tree templates don't work yet

An action request doesn't render a grid's rows or a tree's items, so a button or switch in them couldn't be found again when it posted. A component with a server handler (`EButton OnClick`, `ESwitch OnChange`, `EMenuItem OnClick`, `EChip OnRemove`, an `EForm`, and the like) inside an `EGrid` column, toolbar, empty or error content, or an `ETreeView` item template, therefore fails when the page renders, with an error saying so. In a grid, use an `ERowAction` for per-row actions. Links, client-only components and fields without `OnChange` work anywhere.

### Languages

Built-in text is English until you replace it. For one other language, set `options.Strings`. For an app in several, set `options.StringsFor`, which gets each request's UI culture, as chosen by ASP.NET Core's request localization:

```csharp
builder.Services.AddEmblazor(options => options.StringsFor = culture =>
    culture.TwoLetterISOLanguageName == "de" ? German : new EmblazorStrings());
```

Numbers and dates are shown in `CultureInfo.CurrentCulture`, and `[Display]` names follow each request. See [the decision record](https://github.com/lucashutyler/emblazor/blob/main/docs/decisions/0041-localization.md) for plurals and what the browser still says in its own language.

### Requirements

- .NET 10 or later
- Blazor Web App with static SSR (the default when no interactive render mode is set)
- Antiforgery middleware (`app.UseAntiforgery()`), which is in the default template

Emblazor components also render inside interactive pages, but that isn't their purpose. Use your existing component library there.

## Styling and UI library integration

Emblazor separates *behavior* from *look*. Each component renders stable structure with named styling **slots**, and a **theme** decides which CSS classes each slot gets.

```csharp
// Program.cs: choose a theme once
builder.Services.AddEmblazor(options => options.Theme = EmblazorThemes.Bootstrap);
// or EmblazorThemes.Default, EmblazorThemes.Tailwind, EmblazorThemes.Shadcn, or your own
```

```razor
@* Per-instance tweaks: classes are added to the theme's, not replacing them *@
<EGrid TItem="Person" Items="people" ItemKey="p => p.Id" Class="mb-4"
       Classes="@(new GridClasses { Row = "hover:bg-muted/50", Cell = "py-1" })">
    ...
</EGrid>
```

How the pieces fit:

| Concept | What it is |
|---|---|
| **Slots** | Named parts of a component (`Root`, `Header`, `Row`, `Cell`, `Editor`, ...) exposed as a typed classes record per component (`GridClasses`, `TextFieldClasses`). |
| **Themes** | A set of classes records for every component. Built-in: Default, Bootstrap, Tailwind, Shadcn. Write your own by deriving from any of them. |
| **State** | Exposed as `data-` attributes (`data-state="editing"`, `data-invalid`, `data-selected`), never as theme-specific classes, so every framework can style it: Tailwind `data-[state=editing]:`, Bootstrap or plain CSS attribute selectors. |
| **Tokens** | The Default theme uses `--e-*` CSS custom properties. Framework themes map them to the framework's own variables (`--bs-primary`, shadcn's `--primary`), so your existing palette and dark mode carry through. |

### Integration notes per framework

- **Default:** zero setup. `emblazor.css` and `themes/default.css` load automatically.
- **Bootstrap:** bring Bootstrap the way you already do. The theme uses Bootstrap's own classes (`table`, `form-control`, `btn`, `is-invalid`) and variables.
- **Tailwind:** Tailwind generates CSS only for classes it finds in *your* source, and it can't see class names inside a NuGet DLL. Emblazor ships a manifest of every class its themes use and copies it to `obj/emblazor-tailwind.txt` when your project builds. Add one line to your Tailwind CSS entry, and every class the theme uses is included:

  ```css
  @import "tailwindcss";
  @source "../obj/emblazor-tailwind.txt"; /* relative to this CSS file */
  ```
- **shadcn-style:** shadcn/ui is a React copy-paste library, not a Blazor package, so Emblazor doesn't wrap it. The Shadcn theme reproduces its *look*: Tailwind utilities plus shadcn's CSS-variable tokens (`--background`, `--primary`, `--muted`, `--ring`, ...). If your app already defines those tokens, Emblazor components match them automatically.

Each integration has a full sample app in `samples/`, showing setup, theming and dark mode, and mixing Emblazor components with the framework's own markup on the same page. The [theming guide](https://github.com/lucashutyler/emblazor/blob/main/docs/theming.md) covers setup per framework, overriding slots, and writing your own theme.

## Start from a working app

[`SampleProject`](https://github.com/lucashutyler/emblazor/tree/main/SampleProject) is a small, complete app to learn from or copy: projects, tasks and people, with a
brief and a budget people can edit together. It's built from an empty project with Emblazor's components, its own
colors and no JavaScript, and it keeps its data in a folder, so there's nothing to install.

```bash
dotnet run --project SampleProject
```

Then open http://localhost:5190.

## Run the gallery locally

`samples/Emblazor.Sample` is the gallery behind the live demo: every component with live demos, code and API
tables. Run it to try the parts that need a server too: saving edits, search, uploads and form submits. Switch
between the Default, Bootstrap, Tailwind and shadcn themes and light or dark mode from the header.

```bash
dotnet run --project samples/Emblazor.Sample
```

Then open http://localhost:5180. The framework samples run on ports 5181 (Bootstrap), 5182 (Tailwind) and 5183
(shadcn).

## How it works

You don't need to know this to use Emblazor. It's here for contributors and the curious.

1. **Rendering:** Components render complete, accessible HTML on the server. Without JavaScript, they degrade to working HTML (tables, links, forms).
2. **The client does the UI work.** A small, dependency-free ES module (shipped as a static web asset and loaded automatically) handles sorting, filtering, inline editors, popovers and dialogs in the browser. Most interactions never touch the server.
3. **The server only persists.** When a component needs the server (saving an edit, fetching autocomplete options), its JS posts to the **same page URL** using Blazor's built-in named form handling (`@formname`). Blazor routes the POST to the page and the component invokes your `EventCallback`, such as `OnRowUpdated`. The page is the endpoint, so there's nothing to map.
4. **The response is tiny.** During an action request, data components don't run their queries (`IQueryable` and providers are never enumerated), and Emblazor discards the page HTML and returns a small JSON result instead: success, validation errors, or updated values. The client applies it directly to the DOM.
5. **Server HTML only when needed.** If a cell's display depends on a server-side `RenderFragment` template, the response includes just that region's HTML, never the whole page.
6. **URL state updates one component.** A paged grid's sort, filter and page, a stepper's step and a list paged by an `EPagination` with a `Target` live in the query string, so links work without JavaScript. With it, the runtime asks the page for just that component (or the `ERegion` holding the list) at the new URL, morphs it into place and updates the address bar with the History API: no page load, no lost focus.

This is deliberately different from Blazor's enhanced navigation, which updates the DOM in place but renders and transfers the entire page. Emblazor uses enhanced navigation for moving *between* pages, and its own htmx-style partial updates *within* a page. The ideas come from htmx; the runtime doesn't depend on it.

The result is a SPA-like feel without SignalR or WebAssembly, and your code stays in ordinary `.razor` and `.razor.cs` files.

Because every interaction is a standalone request, there's no circuit to lose, persist or drain.

## Browser support

Chrome and Edge 114, Firefox 125 and Safari 17.4, or later.

In a browser without the [Popover API](https://developer.mozilla.org/en-US/docs/Web/API/Popover_API), menus, tooltips,
autocompletes and the spreadsheet, document editor and presentation aren't enhanced: they stay as the HTML the server
rendered, so a menu lists its items in the page and an autocomplete is a select or a text input. The spreadsheet,
document editor and presentation need JavaScript to do anything. Invoker commands (`commandfor`) are filled in where
they're missing, and `<details name>` only loses its one-open-at-a-time behavior.

## Design principles

1. **The component is the whole API.** Consumers never map endpoints, write JavaScript or add script tags.
2. **Stateless by construction.** No server-side per-user state between requests. Ever.
3. **HTML first.** Everything renders meaningful, accessible HTML without JavaScript, then gets enhanced.
4. **Zero client dependencies.** No htmx, no jQuery, no npm packages shipped to the browser, and no bundler required for consumers.
5. **Feels like Blazor.** Parameters, `EventCallback`s, `RenderFragment`s and generic components follow the conventions Blazor developers already know.
6. **Bring your own CSS framework.** Components don't hardcode any framework's classes. They ship with a built-in default theme and work equally well with Bootstrap, Tailwind or shadcn-style design systems.

## Status and plans

Emblazor is pre-release: the components listed under [What's in the box](https://github.com/lucashutyler/emblazor#whats-in-the-box) work today, and their API
can still change. What's planned, in progress and done is tracked on the
[project board](https://github.com/users/lucashutyler/projects/1), and each item is a GitHub
[issue](https://github.com/lucashutyler/emblazor/issues).

## Contributing

See [CLAUDE.md](https://github.com/lucashutyler/emblazor/blob/main/CLAUDE.md) for architecture rules, coding conventions and testing expectations. They apply to human contributors too.

### Building and testing

```bash
dotnet build Emblazor.slnx -warnaserror
dotnet test --project tests/Emblazor.Tests
node --test "tests/Emblazor.ScriptTests/*.test.mjs"
dotnet test --project tests/Emblazor.IntegrationTests
pwsh tests/Emblazor.BrowserTests/bin/Debug/net10.0/playwright.ps1 install chromium firefox webkit
dotnet test --project tests/Emblazor.BrowserTests
```

The test projects use Microsoft.Testing.Platform, hence `--project`. With a .NET 11 SDK installed, everything also
builds and tests for `net11.0`. Design decisions are recorded in [docs/decisions](https://github.com/lucashutyler/emblazor/tree/main/docs/decisions).

## License

[MIT](https://github.com/lucashutyler/emblazor/blob/main/LICENSE)
