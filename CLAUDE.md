# CLAUDE.md

Guidance for working in the Emblazor codebase. Read this before changing anything. These rules exist to keep the library true to its one promise: **install the package, put a component on a static SSR page, and it works — with no circuit and no plumbing.**

## What this project is

A Blazor component library built for **static server-side rendering**. Components feel interactive through a small client runtime, and every server interaction is a plain HTTP POST to the current page, handled by Blazor's named form handling. See README.md, "How it works".

## Non-negotiable invariants

Breaking any of these is a design change. Stop and raise it rather than working around it.

1. **No interactive render modes.** Library code never sets `@rendermode`, never depends on a SignalR circuit, and never uses `IJSRuntime`. JS interop doesn't exist in static SSR.
2. **No per-user server state between requests.** No static caches keyed by user or session, no `IMemoryCache` holding component state, no session storage. Everything an action needs travels in the request.
3. **Consumers write no plumbing.** Never require a consumer to map an endpoint, add a script or style tag, register middleware beyond `AddEmblazor()`, or write JavaScript. If a feature seems to need one of these, find another design.
4. **The page is the endpoint.** Server interactions POST to the current page URL with a named form handler (`@formname` / `_handler`). Reads of state kept in the URL (a paged grid's sort, a stepper's step, an `EPagination` with a `Target`) GET the page at the new URL as a region query (`docs/decisions/0011-region-queries.md`). Don't add library-owned endpoints without an explicit design decision recorded in `docs/decisions/`.
5. **Client-first updates, small responses.** The browser updates the UI itself. Action responses are compact JSON (success, validation errors, changed values), never full pages. Data components must not enumerate `Items` or call providers during an action request. Return server-rendered HTML only for a specific region whose display depends on a server-side template, and never more than that region.
6. **HTML first.** Every component renders meaningful, accessible HTML before any JavaScript runs. Without JS, a component degrades to something that still works (a table, a link, a submittable form), even if less convenient.
7. **Zero client-side dependencies.** The browser runtime is plain ES modules in `wwwroot/`. No npm packages are shipped to the browser, and no bundler is required to consume the library. Dev-time tooling is fine if it isn't needed to build or consume the package.
8. **Antiforgery always.** Every action POST includes the antiforgery token. Never disable antiforgery validation on a handler.
9. **No framework classes in components.** Components never hardcode Bootstrap, Tailwind or any other framework's class names. All visual classes come from the active theme through slots. See "Styling".

## Architecture

```
src/
  Emblazor/                    Razor class library: components, client runtime, styles
    Components/                One folder per component (EGrid/, ETextField/, ...)
    Actions/                   Action pipeline: form-handler naming, binding, callback invocation
    Rendering/                 Script/style emission, region markers
    Theming/                   Classes records, theme base, built-in themes (Default, Bootstrap, Tailwind, Shadcn)
    wwwroot/
      emblazor.js              Runtime entry: discovers and initializes components
      core/                    Action POST, response region extraction, DOM morphing
      components/              Per-component enhancement modules
      emblazor.css             Structural rules, loaded under every theme
      themes/                  default.css (the Default theme) and framework adapters
  Emblazor.Analyzers/          Roslyn analyzers, packed into the Emblazor package
SampleProject/                 Starter app on the Default theme: small, complete, meant to be copied
samples/
  Emblazor.Sample/             Static SSR app on the Default theme that exercises every component
  Emblazor.Sample.Bootstrap/   Bootstrap integration
  Emblazor.Sample.Tailwind/    Tailwind integration (class manifest via @source)
  Emblazor.Sample.Shadcn/      shadcn-style integration (Tailwind + shadcn tokens)
tests/
  Emblazor.Tests/              bUnit render tests and unit tests
  Emblazor.IntegrationTests/   WebApplicationFactory: real POSTs through the action pipeline
  Emblazor.BrowserTests/       Playwright: client runtime behavior, performance budgets, clipboard corpus
  Emblazor.ScriptTests/        Node: the runtime's pure functions (formulas, parsers, models)
  Emblazor.TestHost/           Probe pages and per-test data that turn the gallery into the tests' app
tools/
  Emblazor.BuildRules/         Analyzers for building this repo only, never packed
  Emblazor.StaticSite/         Exports the running gallery as static pages for GitHub Pages
  Emblazor.ThemeManifest/      Writes the Tailwind class manifest
  PackageSmokeTest/            Installs the packed package into a fresh app
  release/                     Scripts for the release workflow
docs/
  analyzers/                   One page per analyzer rule, which the rule's help link opens
  components/                  Component reference, generated from the gallery by an integration test
  decisions/                   Short architecture decision records (ADRs)
```

There is exactly **one** NuGet package: `Emblazor`. The analyzers are packed into it under `analyzers/dotnet/cs`. Don't split packages without an ADR.

### Interaction model

SPA-like without SignalR, in three layers. Always use the cheapest one that works:

1. **Client-only.** Sorting and filtering loaded data, opening dialogs and menus, showing an edited value. No request.
2. **Action with a JSON result.** Persisting an edit, fetching autocomplete options, running a row action. The server runs the consumer's callback and returns a compact JSON result that the client applies to the DOM.
3. **Action with a partial HTML swap.** Only when the updated display depends on a server-side `RenderFragment`. The response carries the HTML for that one region, which the client morphs into place.

Navigation between pages is Blazor's enhanced navigation, which Emblazor cooperates with but doesn't replace. Within a page, never use navigation to update a component: when a component's state lives in the URL, fetch that component's region and update the URL with the History API.

The partial-update approach is **inspired by htmx, but Emblazor doesn't depend on htmx and doesn't adopt its attribute vocabulary.** The runtime is our own, small, and specific to our components. Don't add htmx or any similar library. Don't add a general-purpose `hx-*`-style attribute language for consumers unless an ADR approves it. Consumers configure behavior through component parameters.

### Action flow

1. The component renders a hidden `<form method="post" @formname="@FormName" @onsubmit="HandleActionAsync">` containing `<AntiforgeryToken />`, and marks its root element with `data-e-id`.
2. The client runtime applies the change to the DOM first where it can. Then it fills the form's fields (action type, key, values) and submits with `fetch` as `FormData`, adding an `Emblazor-Action` request header.
3. Blazor routes the POST to the page. Data components see that this is an action request and skip enumerating their data. The target component reads the posted values and invokes the consumer's `EventCallback`.
4. The action middleware (registered by `AddEmblazor()` through an `IStartupFilter`) discards the page HTML and writes the action result: JSON by default, or the HTML for the single `data-e-id` region when the component asked for a partial swap.
5. The client applies the result. On success it confirms the change, or morphs the region for a partial swap. On a validation error it shows the errors and keeps the user's input. On a server failure it restores the previous value and shows an error.

### Consumer code shape

Consumers write ordinary `.razor` markup plus a `.razor.cs` code-behind (or an `@code` block): parameters, data loading, and `On*` handlers. They never write JavaScript, endpoints, or swap or target attributes. If a feature can only be expressed by asking consumers for any of those, the design is wrong.

### Form names

Form names must be unique per page and **stable across requests**, because the POST has to find the same component again. Derive them from an explicit `Name` parameter, falling back to a per-type default such as `egrid`. When two instances of the same component type on one page lack a `Name`, fail with a clear error at render time rather than guessing. Never derive names from render order, random values or object identity.

### Client runtime

- Initialize from `emblazor.js` on initial load and on Blazor's `enhancedload` event. Initialization must be idempotent: mark initialized elements and skip them.
- Each component module exports `init(element)` and, where needed, `dispose(element)`.
- Use the platform: `<dialog>`, the Popover API, `<details>`, native form validation and constraint attributes. Add custom behavior only where the platform falls short.
- Every server error path shows something to the user (inline error or toast) and restores the previous value. Never fail silently.

## Component API conventions

- Prefix public components with `E` (`EGrid`, `ETextField`). Generic components use `TItem` and `[CascadingTypeParameter]` where children need it.
- Server events are `EventCallback` or `EventCallback<T>` named `On<Something>` (`OnRowUpdated`, `OnSearch`). Event argument types are records that carry everything the handler needs from the request (`RowUpdate<TItem>` exposes `Key`, the changed values, and `ApplyTo`).
- Prefer `Expression<Func<TItem, T>>` for bindable fields so the library can get names, types and setters without strings.
- Mark required parameters with `[EditorRequired]`.
- Match Blazor and QuickGrid naming where an equivalent exists (`Items`, `ItemsProvider`, `ItemKey`, `Title`, `Property`, `Sortable`; ADR 0033 lists the exceptions).
- Treat a public parameter as permanent once released. Discuss before adding one.

## Styling

Emblazor owns behavior and structure. The theme owns the look.

- **Slots.** Every element a consumer might want to style is a named slot on the component's classes record (`GridClasses.Root`, `.Header`, `.Row`, `.Cell`, `.Editor`, ...). Render slot classes through a single helper that merges the theme's classes, the instance's `Classes` and `Class`. Instance classes are added, never replacing the theme's.
- **State as data attributes.** Editing, invalid, selected, disabled, open, pending and similar states are `data-` attributes (`data-state="editing"`, `data-invalid`). Never express state by switching theme classes in component code. Themes can map state to classes only through their own selectors or variants.
- **Structural CSS vs. visual CSS.** `emblazor.css` may contain only what behavior requires (positioning for popovers, the editing overlay, visually hidden helpers); the Default theme's tokens and styles are in `themes/default.css` (ADR 0032). Structural rules must not set colors, fonts, radii or spacing that would fight a framework theme.
- **Vocabulary.** Slot names, state attributes and theme hooks follow ADR 0031.
- **Tokens.** The Default theme uses `--e-*` custom properties. Framework themes map those to the framework's own variables rather than defining new colors.
- **Built-in themes:** Default, Bootstrap, Tailwind, Shadcn. A new slot must be filled in by every built-in theme in the same PR.
- **Tailwind class manifest.** Tailwind can't see classes inside our assembly, so the package ships a generated manifest of every class used by the Tailwind and Shadcn themes, for consumers to reference with `@source`. Generate it from the theme definitions during build; never hand-edit it. A test fails if any theme class is missing from it.
- **shadcn is a look, not a dependency.** It's a React copy-paste library; we reproduce its visual language with Tailwind utilities and its CSS-variable token names. Don't port or vendor its source.
- **Accessibility isn't themeable.** ARIA attributes, roles, focus handling and keyboard behavior live in component code and are identical across themes.

## Security

- Posted values are untrusted input. Bind them to the declared field types and reject anything that doesn't convert. Never reflect posted field names into property access without checking them against the columns or fields the component declared.
- Read-only and non-editable columns must ignore posted values for those fields, even if the client sends them.
- Authorization is the consumer's page-level concern (`[Authorize]` on the page applies to the POST too). Don't add a parallel authorization system. Do document it.
- Output is HTML-encoded by Razor. Never use `MarkupString` with consumer data.

## Coding guidelines

- Omit comments unless they explain something the code can't: a non-obvious constraint, a workaround for an external bug, or why a simpler approach was rejected. Never comment what the code does.
- Let names carry the meaning. Prefer a clear name over a comment; extract a method if a block needs explaining.
- Be concise, but readability beats brevity. No dense one-liners or clever idioms that need a second read.
- Don't add defensive checks for conditions that can't occur. Skip null and bounds checks when the type system, the caller contract or the surrounding code already guarantees the invariant. Validate at trust boundaries: posted form values, consumer-supplied parameters, deserialized data.
- Performance and safety outrank conciseness. Never drop a check, disposal or error path to shorten code.
- Handle errors where they can be acted on. No try/catch that only rethrows or logs and continues.
- No speculative abstraction. No interfaces, generics or options for a single use case. Three similar lines beat a premature helper.
- Prefer early returns over nested conditionals.
- Nullable reference types on, warnings as errors.
- JavaScript follows the same rules: small modules, clear names, no comments restating code.

## Testing

Every behavior change comes with tests. New features cover the primary path and the failure modes that matter. Bug fixes include a regression test.

- **bUnit (`Emblazor.Tests`):** rendered markup, parameter handling, form-name derivation, HTML-without-JS output, slot class merging, `data-` state attributes, every built-in theme filling every slot, and the Tailwind class manifest matching the theme definitions.
- **Integration (`Emblazor.IntegrationTests`):** real POSTs through `WebApplicationFactory` against sample pages. Verify that callbacks fire with correct arguments, antiforgery is enforced, invalid posted values are rejected, read-only fields are ignored, and the response contains the updated region.
- **Script (`Emblazor.ScriptTests`):** Node's built-in runner, no packages, for modules that need no DOM, such as the formula engine and the parsers.
- **Browser (`Emblazor.BrowserTests`):** Playwright for client runtime behavior, such as editing a cell and seeing the update, error restore, enhanced navigation re-init and focus preservation. Keep this suite focused on behavior the other two levels can't see.

Rules:

- Test behavior, not implementation. Assert on markup, responses and observable effects. Don't mock internals or assert call counts unless the interaction is the contract.
- Descriptive test names instead of comments. Extract shared setup only when it's genuinely repeated.
- No tests that restate the code or pass regardless of the implementation. No tests for trivial getters or framework behavior.
- Run the relevant suites after changes and report the results. Never claim tests pass without running them.

```bash
dotnet build -warnaserror
dotnet test --project tests/Emblazor.Tests
node --test "tests/Emblazor.ScriptTests/*.test.mjs"   # requires Node 22 or later
dotnet test --project tests/Emblazor.IntegrationTests
dotnet test --project tests/Emblazor.BrowserTests   # requires: pwsh tests/Emblazor.BrowserTests/bin/Debug/net10.0/playwright.ps1 install
```

## Adding a component

1. Check the component's issue on the [project board](https://github.com/users/lucashutyler/projects/1) and the invariants. If the component needs something the invariants forbid, stop and write an ADR first.
2. Build the HTML-only version first and test its markup with bUnit.
3. Add server actions through the shared action pipeline. Don't create a one-off POST mechanism.
4. Add the client enhancement module in `wwwroot/components/`.
5. Define the component's classes record and fill every slot in all built-in themes. Expose state as `data-` attributes.
6. Add a page to the Default sample that exercises every parameter and event. Its theme switcher shows the page in all four themes: check that it looks right in each, in light and dark mode. The Bootstrap, Tailwind and Shadcn samples show how to integrate a framework, not every component, so add to them only when the component needs something from the integration. Then rewrite `docs/components` by running the integration tests with `EMBLAZOR_UPDATE_DOCS=1`.
7. Add integration tests for each action and browser tests for the client behavior.
8. List the component in the README under "What's in the box".

## Working style

- Keep changes small and focused: one component or one pipeline change per PR.
- When a design question comes up that this file doesn't answer, record the decision as a short ADR in `docs/decisions/NNNN-title.md` (context, decision, consequences) and follow it afterward.
- Never give time estimates unless explicitly asked.
- Target framework: `net10.0` (LTS) minimum. Add later targets as they ship, without dropping the LTS.
