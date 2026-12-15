# Emblazor

**Interactive-feeling Blazor components for static server-side rendering. No SignalR circuit, no WebAssembly payload, no endpoints to wire up.**

[![CI](https://github.com/lucashutyler/emblazor/actions/workflows/ci.yml/badge.svg)](https://github.com/lucashutyler/emblazor/actions/workflows/ci.yml)

**[Try the live gallery →](https://lucashutyler.github.io/emblazor/)** in the [Default](https://lucashutyler.github.io/emblazor/), [Bootstrap](https://lucashutyler.github.io/emblazor/bootstrap/),
[Tailwind](https://lucashutyler.github.io/emblazor/tailwind/) or [shadcn](https://lucashutyler.github.io/emblazor/shadcn/) theme, light or dark.

[![The same Emblazor grid in the Default, Bootstrap, Tailwind and shadcn themes, mid-edit and sorted](docs/images/themes.png)](https://lucashutyler.github.io/emblazor/)

The live gallery is a static copy on GitHub Pages. Everything that runs in the browser works there, and edits stick
until you reload, but nothing is saved, and searching and submitting need a server.
[Run the gallery locally](#run-the-gallery-locally) to try everything.

Install the package, put a component on a static SSR page, and it works:

```razor
@page "/people"

<EGrid TItem="Person" Items="people" Key="p => p.Id" OnRowUpdated="SaveAsync">
    <EColumn Header="Name" Field="p => p.Name" Editable="true" Sortable="true" Filterable="true" />
    <EColumn Header="Status" Field="p => p.Status" Editable="true" />
    <EColumn Header="Hired" Field="p => p.Hired" Format="yyyy-MM-dd" Sortable="true" />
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

## What's in the box

| | |
|---|---|
| **Data** | [Grid](https://lucashutyler.github.io/emblazor/components/grid) with inline editing, sorting, filtering, paging, row actions and export · [Chart](https://lucashutyler.github.io/emblazor/components/chart) · [Tree view](https://lucashutyler.github.io/emblazor/components/tree-view) · [Chip](https://lucashutyler.github.io/emblazor/components/chip) |
| **Documents** | [Spreadsheet](https://lucashutyler.github.io/emblazor/components/spreadsheet) with formulas and millions of rows · [Document editor](https://lucashutyler.github.io/emblazor/components/document-editor) · [Presentation](https://lucashutyler.github.io/emblazor/components/presentation), all saving as they're edited, by several people at once |
| **Forms** | [Form](https://lucashutyler.github.io/emblazor/components/form) · [Text field](https://lucashutyler.github.io/emblazor/components/text-field) · [Number field](https://lucashutyler.github.io/emblazor/components/number-field) · [Date and time fields](https://lucashutyler.github.io/emblazor/components/date-and-time-fields) · [Select](https://lucashutyler.github.io/emblazor/components/select) · [Autocomplete](https://lucashutyler.github.io/emblazor/components/autocomplete) · [Checkbox and switch](https://lucashutyler.github.io/emblazor/components/checkbox-and-switch) · [Radio group](https://lucashutyler.github.io/emblazor/components/radio-group) · [File upload](https://lucashutyler.github.io/emblazor/components/file-upload) · [Button](https://lucashutyler.github.io/emblazor/components/button) |
| **Overlays and feedback** | [Dialog](https://lucashutyler.github.io/emblazor/components/dialog) · [Menu](https://lucashutyler.github.io/emblazor/components/menu) · [Tooltip](https://lucashutyler.github.io/emblazor/components/tooltip) · [Toast](https://lucashutyler.github.io/emblazor/components/toast) · [Alert](https://lucashutyler.github.io/emblazor/components/alert) · [Badge](https://lucashutyler.github.io/emblazor/components/badge) · [Progress](https://lucashutyler.github.io/emblazor/components/progress) · [Spinner](https://lucashutyler.github.io/emblazor/components/spinner) |
| **Layout and navigation** | [App shell](https://lucashutyler.github.io/emblazor/components/app-shell) · [Nav menu](https://lucashutyler.github.io/emblazor/components/nav-menu) · [Tabs](https://lucashutyler.github.io/emblazor/components/tabs) · [Accordion](https://lucashutyler.github.io/emblazor/components/accordion) · [Card](https://lucashutyler.github.io/emblazor/components/card) · [Breadcrumbs](https://lucashutyler.github.io/emblazor/components/breadcrumbs) · [Pagination and region](https://lucashutyler.github.io/emblazor/components/pagination) · [Stepper](https://lucashutyler.github.io/emblazor/components/stepper) |

Every component renders accessible HTML that works before JavaScript loads, and ships with four themes (Default,
Bootstrap, Tailwind and shadcn), each in light and dark.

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

That's it. Scripts and styles load automatically the first time an Emblazor component renders on a page.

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
  sample's [`LedgerStore`](samples/Emblazor.Sample/Data/LedgerStore.cs) is a complete one with a million rows.
- **Files.** The spreadsheet opens and exports CSV, the document Markdown. Excel, Word and PowerPoint files can't be
  opened, but what's copied from those programs can be pasted.

The [performance budgets](docs/performance.md) say how large documents can be, and
[ADR 0012](docs/decisions/0012-advanced-tools.md) and [ADR 0013](docs/decisions/0013-live-save-protocol.md) how it works.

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

// ❌ Doesn't work: selectedPerson was set during a previous render, which no longer exists
private async Task SaveAsync(RowUpdate<Person> update)
{
    update.ApplyTo(selectedPerson);
    await db.SaveChangesAsync();
}
```

A bundled Roslyn analyzer (EMB0001) warns when a handler reads state that isn't rebuilt per request, like `selectedPerson` above.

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
<EGrid TItem="Person" Items="people" Key="p => p.Id" Class="mb-4"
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

- **Default:** zero setup. `emblazor.css` loads automatically.
- **Bootstrap:** bring Bootstrap the way you already do. The theme uses Bootstrap's own classes (`table`, `form-control`, `btn`, `is-invalid`) and variables.
- **Tailwind:** Tailwind generates CSS only for classes it finds in *your* source, and it can't see class names inside a NuGet DLL. Emblazor ships a manifest of every class its themes use and copies it to `obj/emblazor-tailwind.txt` when your project builds. Add one line to your Tailwind CSS entry, and every class the theme uses is included:

  ```css
  @import "tailwindcss";
  @source "../obj/emblazor-tailwind.txt"; /* relative to this CSS file */
  ```
- **shadcn-style:** shadcn/ui is a React copy-paste library, not a Blazor package, so Emblazor doesn't wrap it. The Shadcn theme reproduces its *look*: Tailwind utilities plus shadcn's CSS-variable tokens (`--background`, `--primary`, `--muted`, `--ring`, ...). If your app already defines those tokens, Emblazor components match them automatically.

Each integration has a full sample app in `samples/`, showing setup, theming and dark mode, and mixing Emblazor components with the framework's own markup on the same page. The [theming guide](docs/theming.md) covers setup per framework, overriding slots, and writing your own theme.

## Start from a working app

[`SampleProject`](SampleProject) is a small, complete app to learn from or copy: projects, tasks and people, with a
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

## Design principles

1. **The component is the whole API.** Consumers never map endpoints, write JavaScript or add script tags.
2. **Stateless by construction.** No server-side per-user state between requests. Ever.
3. **HTML first.** Everything renders meaningful, accessible HTML without JavaScript, then gets enhanced.
4. **Zero client dependencies.** No htmx, no jQuery, no npm packages shipped to the browser, and no bundler required for consumers.
5. **Feels like Blazor.** Parameters, `EventCallback`s, `RenderFragment`s and generic components follow the conventions Blazor developers already know.
6. **Bring your own CSS framework.** Components don't hardcode any framework's classes. They ship with a built-in default theme and work equally well with Bootstrap, Tailwind or shadcn-style design systems.

## Roadmap

Checked items are done. The order is the planned order within each milestone.

### Milestone 0 — Foundation

- [x] Solution structure, CI build, NuGet packaging (single package; analyzer bundled)
- [x] `AddEmblazor()` service registration
- [x] Automatic per-request script and style emission (deduplicated)
- [x] Action pipeline: named form handler, antiforgery, binding, `EventCallback` invocation
- [x] Action response middleware (auto-registered): discard page HTML, return JSON result
- [x] Data components skip enumeration during action requests
- [x] Client runtime: action POST, JSON result application, error restore
- [x] Region HTML responses for server-templated content (opt-in per column/component), applied by DOM morphing
- [x] Enhanced navigation compatibility (`enhancedload` re-initialization, `data-permanent` handling)
- [x] Styling slot system: per-component classes records, `Class` / `Classes` parameters, `data-` state attributes
- [x] Theme registration (`options.Theme`) and the Default theme with `--e-*` tokens, light and dark
- [x] Sample app covering every component
- [x] Analyzer: handler reads state not rebuilt per request (EMB0001)
- [x] Static preview (`options.StaticPreview`) for pages exported to a static host: edits stay in the browser, server-only actions say so

### Milestone 1 — Data grid (the flagship)

- [x] `EGrid` / `EColumn`: render, server-side sort and paging through query string
- [x] Client-side sort and filter for loaded rows
- [x] Templated columns (`RenderFragment<TItem>`) with `SortBy` value
- [x] Inline cell editing → `OnRowUpdated`
- [x] Validation errors returned and shown per cell
- [x] Row selection → `OnSelectionChanged`
- [x] Row actions (edit, delete, custom) → `OnRowAction`
- [x] Server paging for large datasets (`IQueryable`, EF Core friendly)
- [x] Column resize, reorder and visibility (client-side, persisted in `localStorage`)
- [x] CSV export
- [x] Empty, loading and error states

### Milestone 2 — Styling integration prototypes

Prove the slot and theme design against real frameworks before building out the component catalog. Each prototype is a sample app using `EGrid`, `ETextField`, `EButton` and `EDialog` (minimal versions built for the prototype) alongside the framework's own markup.

- [x] `samples/Emblazor.Sample.Bootstrap`: Bootstrap theme, Bootstrap variables, color modes
- [x] `samples/Emblazor.Sample.Tailwind`: Tailwind theme, `@source` class manifest, `data-[state=...]` variants
- [x] `samples/Emblazor.Sample.Shadcn`: Shadcn theme, shadcn token set, dark mode via the `.dark` class
- [x] Generated Tailwind class manifest, with a test that fails when a theme uses a class that isn't in it
- [x] Integration guide per framework (setup, overriding slots, writing a custom theme)
- [ ] Review: adjust slot names and the classes API from what the prototypes revealed, before Milestone 3

### Milestone 3 — Forms and inputs

- [x] `EForm` with DataAnnotations validation, server round trip and field-level errors
- [x] `ETextField` (text, email, password, multiline)
- [x] `ENumericField`
- [x] `EDateField` / `EDateTimeField` (native inputs, enhanced)
- [x] `ESelect`
- [x] `EAutocomplete` with server search → `OnSearch` returning options
- [x] `ECheckbox` / `ESwitch`
- [x] `ERadioGroup`
- [x] `EFileUpload` (multipart, progress)
- [x] `EButton` with pending state during actions

### Milestone 4 — Overlays and feedback

- [x] `EDialog` (native `<dialog>`), including confirm dialogs
- [x] `EMenu` / dropdown (Popover API)
- [x] `ETooltip`
- [x] `EToast` (server-issued from any handler, shown after the response)
- [x] `EAlert`
- [x] `EProgress` / `ESpinner`

### Milestone 5 — Layout and navigation

- [x] `EAppShell` (app bar, drawer, content)
- [x] `ENavMenu` with active-route highlighting
- [x] `ETabs` (client-side panels; optional query string sync)
- [x] `EAccordion` (built on `<details>`)
- [x] `EBreadcrumbs`
- [x] `ECard`
- [x] `EPagination` (standalone), with `Target` updating an `ERegion` in place
- [x] `EChip` / `EBadge`

### Milestone 6 — Documents

- [x] Live saves: change sets over the action pipeline, check-outs, a heartbeat, recovery after a lost connection
- [x] `ESpreadsheet` (formulas, range loading for millions of rows, CSV)
- [x] `EDocumentEditor` (rich text, lists, tables, images, Markdown)
- [x] `EPresentation` (text, shapes, images, tables, notes, full-screen show)
- [x] Performance budgets and a clipboard and file corpus, run in CI
- [ ] Excel files

### Milestone 7 — Later

- [x] `ETreeView`
- [x] `EChart` (SVG, server-rendered with client tooltips)
- [x] `EStepper` / wizard with step state in the request
- [ ] Keyboard navigation and screen-reader audit across all components
- [ ] Localization of built-in strings

## Contributing

See [CLAUDE.md](CLAUDE.md) for architecture rules, coding conventions and testing expectations. They apply to human contributors too.

### Building and testing

```bash
dotnet build Emblazor.slnx -warnaserror
dotnet test --project tests/Emblazor.Tests
node --test "tests/Emblazor.ScriptTests/*.test.mjs"
dotnet test --project tests/Emblazor.IntegrationTests
pwsh tests/Emblazor.BrowserTests/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test --project tests/Emblazor.BrowserTests
```

The test projects use Microsoft.Testing.Platform, hence `--project`. With a .NET 11 SDK installed, everything also
builds and tests for `net11.0`. Design decisions are recorded in [docs/decisions](docs/decisions).

## License

[MIT](LICENSE)
