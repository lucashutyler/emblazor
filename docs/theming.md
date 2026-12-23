# Theming and framework integration

Emblazor owns behavior and structure; a **theme** owns the look. Every element a component renders is a named
**slot**, and the theme supplies the CSS classes for each slot. State (editing, invalid, selected, open, pending)
is never a class: it's a `data-` or `aria-` attribute that your CSS or framework variants style.

This guide covers setting up each built-in theme, adjusting it, and writing your own.

## Choosing a theme

```csharp
// Program.cs
builder.Services.AddEmblazor(options => options.Theme = EmblazorThemes.Bootstrap);
```

Built-in themes: `EmblazorThemes.Default`, `Bootstrap`, `Tailwind` and `Shadcn`. To use different themes in
different parts of one app (a marketing area and an admin area, say), wrap a subtree in `EThemeProvider`:

```razor
<EThemeProvider Theme="EmblazorThemes.Tailwind">
    @Body
</EThemeProvider>
```

Every theme used on a page gets its stylesheets linked. The toast region and the confirm dialog are made once per
page and take the classes of the theme of the first Emblazor component on it.

Every theme used on a page gets its stylesheets linked. The toast region and the confirm dialog are made once per
page and take the classes of the theme of the first component on it, so put the theme you want for them on whatever
renders first (or configure it with `AddEmblazor`).

## Default

Nothing to set up. `themes/default.css` loads with the first component on the page and styles everything through
`--e-*` custom properties. It follows the system color scheme, or you can force one with `data-e-mode="dark"`
(or `light`), or a `dark`/`light` class on `<html>`.

Retheme it by overriding tokens:

```css
:root {
    --e-primary: #7c3aed;
    --e-primary-hover: #6d28d9;
    --e-radius: 0.25rem;
    --e-font: "Inter", system-ui, sans-serif;
}
```

The order your stylesheet loads in doesn't matter. Your values apply in light and dark mode alike, so give a color its
dark value too, under `@media (prefers-color-scheme: dark)` or the `data-e-mode` or class you switch with.
[`SampleProject/wwwroot/app.css`](../SampleProject/wwwroot/app.css) does both.

Chart series use `--e-chart-1` to `--e-chart-6`; the other themes set those from their framework's palette.

The full token list is at the top of
[`themes/default.css`](../src/Emblazor/wwwroot/themes/default.css): surfaces (`--e-bg`, `--e-surface`, `--e-muted`, ...),
text, borders, the `primary`/`danger`/`success`/`warning`/`info` scales, radii, shadows and fonts.

## Bootstrap 5.3

1. Load Bootstrap's CSS the way you already do (CDN, LibMan, npm, Sass build).
2. `options.Theme = EmblazorThemes.Bootstrap`.

Components use Bootstrap's own classes (`table`, `form-control`, `btn btn-primary`, `card`, `dropdown-menu`). A
small adapter stylesheet loads automatically and maps Emblazor's state attributes onto Bootstrap's variables
(for example `data-invalid` gets the `is-invalid` look, a selected grid row uses `--bs-table-bg-state`). Because it
only uses Bootstrap variables, a customized Bootstrap build or a Bootswatch theme carries through.

Color modes work as in Bootstrap: set `data-bs-theme="dark"` on `<html>` or any container.

See [`samples/Emblazor.Sample.Bootstrap`](../samples/Emblazor.Sample.Bootstrap).

## Tailwind CSS v4

Tailwind only generates classes it finds in your source, and it can't look inside the Emblazor DLL. The package
carries a manifest of every class its themes use and copies it to `obj/emblazor-tailwind.txt` when you build.

1. `options.Theme = EmblazorThemes.Tailwind`.
2. Point Tailwind at the manifest from your CSS entry file (the path is relative to that file):

   ```css
   @import "tailwindcss";
   @source "../obj/emblazor-tailwind.txt";
   ```

3. Build your CSS as usual (`npx @tailwindcss/cli -i styles/app.css -o wwwroot/app.css`) and link it from
   `App.razor`.

The manifest is copied by `dotnet build`, so it doesn't exist after only a restore. Build the project once before the
first Tailwind build, and in CI or a Dockerfile run `dotnet build` before the Tailwind step: Tailwind doesn't fail on a
missing `@source` file, it silently leaves the theme's classes out. If you set
`BaseIntermediateOutputPath`, or want the manifest elsewhere, set the MSBuild property
`EmblazorTailwindManifest` to the path you want.

The theme's classes include `dark:` variants, so dark mode follows whatever `dark` variant you configure (the
media query by default, or `@custom-variant dark (&:is(.dark *));` for a class toggle).

See [`samples/Emblazor.Sample.Tailwind`](../samples/Emblazor.Sample.Tailwind).

## shadcn look

shadcn/ui is a React copy-paste library, so Emblazor doesn't wrap it. The Shadcn theme reproduces its look
with Tailwind utilities on shadcn's CSS variable tokens (`--background`, `--foreground`, `--primary`, `--muted`,
`--border`, `--ring`, `--radius`, ...).

Charts take their series colors from `--chart-1` to `--chart-5`, with `--primary` for a sixth series. A shadcn palette
has them; if yours doesn't, define all five, or those series have no color.

1. Set up Tailwind as above, with `options.Theme = EmblazorThemes.Shadcn`.
2. Define shadcn's tokens and map them into Tailwind with `@theme inline`, exactly as a shadcn project does. Any
   palette from the shadcn themes page works.
3. Use the `.dark` class for dark mode: `@custom-variant dark (&:is(.dark *));` plus a `.dark { ... }` token block.

See [`samples/Emblazor.Sample.Shadcn`](../samples/Emblazor.Sample.Shadcn) for a complete `app.css`.

## Adjusting a theme

### One instance

Every component takes `Class` (added to its root element) and `Classes` (a classes record with any slots you want
to add to). Instance classes are **added** to the theme's classes, never replacing them:

```razor
<EGrid TItem="Person" Items="people" ItemKey="p => p.Id" Class="mb-4"
       Classes="@(new GridClasses { Row = "hover:bg-muted/50", Cell = "py-1" })">
    ...
</EGrid>
```

Other attributes you put on a component (`id`, `data-testid`, `aria-*`) go to one predictable element:

| Component | Element |
|-----------|---------|
| A field | Its control: the input, textarea or select. A radio group's is the fieldset, its root |
| `ENavLink`, `ENavGroup` | The `<a>`, the `<details>`, not the list item around it |
| Anything else | The root element |

An `id` and an `aria-describedby` you pass are kept: a field's label, hint and error point at your id, and your
description is read before the field's own. One exception: `EDialog`'s `<dialog>` takes its id from `Name`, so that
`OpenDialog` can find it, and yours goes on the panel inside. An `EForm` that an `EStep` submits can't take an `id`.

Children that only describe a part of their parent (`EColumn`, `ETemplateColumn`, `ERowAction`, `ETab`, `EStep`,
`EBreadcrumb`, `EChartSeries`, `EOption`) render no element of their own, so an attribute they don't declare is an
error rather than something dropped.

### The whole app

Themes are records, so derive a variant with `with`. This replaces the slot's classes everywhere:

```csharp
var theme = EmblazorThemes.Bootstrap with
{
    Button = EmblazorThemes.Bootstrap.Button with { Root = "btn rounded-pill" },
    Grid = EmblazorThemes.Bootstrap.Grid with { Table = "table table-sm table-striped align-middle" },
};

builder.Services.AddEmblazor(options => options.Theme = theme);
```

If you change Tailwind classes this way, Tailwind won't find them in the manifest. Put the new classes somewhere
Tailwind scans (the C# file that defines the theme works, since Tailwind reads `.cs` files in your project).

### Fields, buttons and variants

`Field` holds what every field shares (`Label`, `Hint`, `Error`, `Input` and the rest), so one change restyles them all.
A field's own record sets one of these only where that field differs, and then it replaces the shared one:

```csharp
var theme = EmblazorThemes.Default with
{
    Field = EmblazorThemes.Default.Field with { Label = "acme-label" },
};
```

Buttons inside components (grid toolbar and row actions, stepper Back and Next, a tree's Save, a menu's trigger) are
built from `Button`, so restyling `Button` reaches them. The component's own slot, such as `GridClasses.ToolbarButton`,
only adds to that.

`ButtonClasses.Variant(...)` and `Size(...)`, `BadgeClasses.Variant(...)`, `SpinnerClasses.Size(...)` and `Level(...)` on
alerts and toasts give you the slot for an enum value, for markup of your own that should match.

`EAccordionItem`, `ENavLink`, `ENavGroup` and `EMenuItem` take their parent's classes record as their own `Classes`.

### Writing your own theme

Start from the closest built-in theme and replace what you need; everything you don't replace keeps that theme's
classes. A theme built from scratch (`new EmblazorTheme { Name = "acme", ... }`) leaves the components you don't
set with empty slots, which render unstyled but fully working HTML.

```csharp
public static class AcmeTheme
{
    public static EmblazorTheme Instance { get; } = EmblazorThemes.Default with
    {
        Name = "acme",
        Stylesheets = [.. EmblazorThemes.Default.Stylesheets, "css/acme.css"], // loaded after emblazor.css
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

`Stylesheets` carries what the theme needs beyond class names: the Default theme's own look
(`themes/default.css`, which a theme derived from it keeps), or an adapter like Bootstrap's that maps state
attributes to your design system when class variants can't. A theme built from scratch starts with none.

`emblazor.css` itself holds only the structural rules behavior needs, and loads under every theme.

## Right-to-left

Set `dir="rtl"` on `<html>` (or any container). Styles use logical properties, popovers open from the side the text
starts on, and arrow keys in tabs, trees and grids follow the reading direction.

- With the Bootstrap theme, load Bootstrap's `bootstrap.rtl.min.css`, as Bootstrap asks of any right-to-left page.
- The spreadsheet's sheet stays left-to-right.
- Positions on a presentation slide are the author's and aren't mirrored.

## Content-Security-Policy

Emblazor adds no inline `<script>` or `<style>` elements, and components render no `style` attributes except where
the value is one you chose:

| Renders a `style` attribute | When |
|-----------------------------|------|
| `EColumn` / `ETemplateColumn` | `Width` is set |
| `EAppShell` | `SidebarWidth` is set |
| `EChart` legend swatches | a series has its own `Color` |
| `EPresentation` and `EDocumentEditor` content | the author gave a slide, element or text a position, color, size or alignment |

If you use any of these under a strict policy, add `style-src-attr 'unsafe-inline'`; `style-src` itself can stay
strict. The runtime sets styles through the CSSOM, which policies don't block, but a region the server renders again
is applied to the page as attributes and needs the same directive.

## Styling state

State is always an attribute, so any CSS approach can style it. These attributes, your slot classes,
`data-e="<component>"` on a component's root and `data-e-glyph` on a text glyph are what a theme may rely on; other
`data-e-*` attributes belong to the runtime and may change
([ADR 0031](decisions/0031-slot-and-state-vocabulary.md)).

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
| `data-align` | grid cells and headers | Column alignment |
| `data-command` | editor toolbar buttons | Which command the button runs |
| `data-actions` | card headers | The header has actions |

```css
/* Plain CSS */
[data-e="grid"] td[data-invalid] { outline: 2px solid crimson; }
```

```html
<!-- Tailwind, inside a custom theme's slot classes -->
"data-[invalid]:border-red-500 data-[state=editing]:ring-2"
```

Accessibility attributes (roles, `aria-*`, focus handling, keyboard behavior) live in component code and are the
same in every theme.
