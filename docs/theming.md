# Theming and framework integration

KindlingUI owns behavior and structure; a **theme** owns the look. Every element a component renders is a named
**slot**, and the theme supplies the CSS classes for each slot. State (editing, invalid, selected, open, pending)
is never a class: it's a `data-` or `aria-` attribute that your CSS or framework variants style.

This guide covers setting up each built-in theme, adjusting it, and writing your own.

## Choosing a theme

```csharp
// Program.cs
builder.Services.AddKindlingUI(options => options.Theme = KindlingThemes.Bootstrap);
```

Built-in themes: `KindlingThemes.Default`, `Bootstrap`, `Tailwind` and `Shadcn`. To use different themes in
different parts of one app (a marketing area and an admin area, say), wrap a subtree in `KThemeProvider`:

```razor
<KThemeProvider Theme="KindlingThemes.Tailwind">
    @Body
</KThemeProvider>
```

## Default

Nothing to set up. `kindling.css` loads with the first component on the page and styles everything through
`--k-*` custom properties. It follows the system color scheme, or you can force one with `data-k-mode="dark"`
(or `light`), or a `dark`/`light` class on `<html>`.

Retheme it by overriding tokens:

```css
:root {
    --k-primary: #7c3aed;
    --k-primary-hover: #6d28d9;
    --k-radius: 0.25rem;
    --k-font: "Inter", system-ui, sans-serif;
}
```

The full token list is at the top of section 2 in
[`kindling.css`](../src/KindlingUI/wwwroot/kindling.css): surfaces (`--k-bg`, `--k-surface`, `--k-muted`, ...),
text, borders, the `primary`/`danger`/`success`/`warning`/`info` scales, radii, shadows and fonts.

## Bootstrap 5.3

1. Load Bootstrap's CSS the way you already do (CDN, LibMan, npm, Sass build).
2. `options.Theme = KindlingThemes.Bootstrap`.

Components use Bootstrap's own classes (`table`, `form-control`, `btn btn-primary`, `card`, `dropdown-menu`). A
small adapter stylesheet loads automatically and maps KindlingUI's state attributes onto Bootstrap's variables
(for example `data-invalid` gets the `is-invalid` look, a selected grid row uses `--bs-table-bg-state`). Because it
only uses Bootstrap variables, a customized Bootstrap build or a Bootswatch theme carries through.

Color modes work as in Bootstrap: set `data-bs-theme="dark"` on `<html>` or any container.

See [`samples/KindlingUI.Sample.Bootstrap`](../samples/KindlingUI.Sample.Bootstrap).

## Tailwind CSS v4

Tailwind only generates classes it finds in your source, and it can't look inside the KindlingUI DLL. The package
carries a manifest of every class its themes use and copies it to `obj/kindling-tailwind.txt` when you build.

1. `options.Theme = KindlingThemes.Tailwind`.
2. Point Tailwind at the manifest from your CSS entry file (the path is relative to that file):

   ```css
   @import "tailwindcss";
   @source "../obj/kindling-tailwind.txt";
   ```

3. Build your CSS as usual (`npx @tailwindcss/cli -i styles/app.css -o wwwroot/app.css`) and link it from
   `App.razor`.

Build the project once before the first Tailwind build so the manifest exists. If you set
`BaseIntermediateOutputPath`, or want the manifest elsewhere, set the MSBuild property
`KindlingTailwindManifest` to the path you want.

The theme's classes include `dark:` variants, so dark mode follows whatever `dark` variant you configure (the
media query by default, or `@custom-variant dark (&:is(.dark *));` for a class toggle).

See [`samples/KindlingUI.Sample.Tailwind`](../samples/KindlingUI.Sample.Tailwind).

## shadcn look

shadcn/ui is a React copy-paste library, so KindlingUI doesn't wrap it. The Shadcn theme reproduces its look
with Tailwind utilities on shadcn's CSS variable tokens (`--background`, `--foreground`, `--primary`, `--muted`,
`--border`, `--ring`, `--radius`, ...).

1. Set up Tailwind as above, with `options.Theme = KindlingThemes.Shadcn`.
2. Define shadcn's tokens and map them into Tailwind with `@theme inline`, exactly as a shadcn project does. Any
   palette from the shadcn themes page works.
3. Use the `.dark` class for dark mode: `@custom-variant dark (&:is(.dark *));` plus a `.dark { ... }` token block.

See [`samples/KindlingUI.Sample.Shadcn`](../samples/KindlingUI.Sample.Shadcn) for a complete `app.css`.

## Adjusting a theme

### One instance

Every component takes `Class` (added to its root element) and `Classes` (a classes record with any slots you want
to add to). Instance classes are **added** to the theme's classes, never replacing them:

```razor
<KGrid TItem="Person" Items="people" Key="p => p.Id" Class="mb-4"
       Classes="@(new GridClasses { Row = "hover:bg-muted/50", Cell = "py-1" })">
    ...
</KGrid>
```

Other attributes you put on a component (`id`, `data-testid`, `aria-*`) pass through to its root element.

### The whole app

Themes are records, so derive a variant with `with`. This replaces the slot's classes everywhere:

```csharp
var theme = KindlingThemes.Bootstrap with
{
    Button = KindlingThemes.Bootstrap.Button with { Root = "btn rounded-pill" },
    Grid = KindlingThemes.Bootstrap.Grid with { Table = "table table-sm table-striped align-middle" },
};

builder.Services.AddKindlingUI(options => options.Theme = theme);
```

If you change Tailwind classes this way, Tailwind won't find them in the manifest. Put the new classes somewhere
Tailwind scans (the C# file that defines the theme works, since Tailwind reads `.cs` files in your project).

### Writing your own theme

Start from the closest built-in theme and replace what you need; everything you don't replace keeps that theme's
classes. A theme built from scratch (`new KindlingTheme { Name = "acme", ... }`) leaves the components you don't
set with empty slots, which render unstyled but fully working HTML.

```csharp
public static class AcmeTheme
{
    public static KindlingTheme Instance { get; } = KindlingThemes.Default with
    {
        Name = "acme",
        Stylesheet = "css/acme-states.css", // optional: loaded automatically after kindling.css
        Button = new ButtonClasses
        {
            Root = "acme-button",
            Primary = "acme-button--primary",
            Secondary = "acme-button--secondary",
            // ...
        },
    };
}
```

`Stylesheet` is for the same job the Bootstrap adapter does: mapping state attributes to your design system when
it can't be done with class variants.

## Styling state

State is always an attribute, so any CSS approach can style it:

| Attribute | Where | Meaning |
|-----------|-------|---------|
| `data-state="editing"` / `"pending"` / `"saved"` / `"invalid"` | grid cells | Inline editing lifecycle |
| `data-state="saving"` / `"saved"` | autosaving fields | Autosave lifecycle |
| `data-state="uploading"` / `"uploaded"` / `"invalid"` | file uploads | Upload lifecycle |
| `data-state="dragover"` | file upload drop zone | Files are being dragged over it |
| `data-state="loading"` | tree items | Children are being fetched |
| `data-state="complete"` / `"current"` / `"upcoming"` | stepper steps | Where each step stands |
| `data-state="determinate"` / `"indeterminate"` | progress bars | Whether the value is known |
| `data-invalid` | fields | The value failed validation |
| `data-selected`, `aria-selected` | grid rows, options, tree rows | Selected |
| `data-active` | nav menu groups | The group contains the current page |
| `data-orientation` | radio groups | Horizontal or vertical layout |
| `data-pending` | buttons, forms | A server action is in flight |
| `data-disabled`, `disabled` | fields, buttons | Disabled |
| `:popover-open`, `[open]` | menus, dialogs, accordions | Open |
| `aria-current="page"` | navigation, pagination | Current item |
| `data-variant` | buttons, badges | The chosen variant |
| `data-level` | alerts, toasts | Info, success, warning or error |

```css
/* Plain CSS */
[data-k="grid"] td[data-invalid] { outline: 2px solid crimson; }
```

```html
<!-- Tailwind, inside a custom theme's slot classes -->
"data-[invalid]:border-red-500 data-[state=editing]:ring-2"
```

Accessibility attributes (roles, `aria-*`, focus handling, keyboard behavior) live in component code and are the
same in every theme.
