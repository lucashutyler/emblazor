# 0006: Themes may ship an adapter stylesheet for state styling

## Context

Components express state as `data-` attributes (`data-invalid`, `data-state="editing"`, `aria-current`) and never
switch classes for state. Utility frameworks style state with variants (`data-[invalid]:border-red-500`), but
Bootstrap expresses state with classes (`.is-invalid`, `.active`) that components aren't allowed to toggle.

## Decision

`KindlingTheme.Stylesheet` names an optional stylesheet that `KindlingAssets` links automatically after
`kindling.css`. The Bootstrap theme uses `themes/bootstrap.css`, which maps KindlingUI's state attributes onto
Bootstrap's own CSS variables and component rules (for example the invalid field border, the selected grid row
via `--bs-table-bg-state`, `aria-current` in pagination). An adapter may only use the framework's variables;
it never defines colors of its own. Tailwind and shadcn need no adapter, because their slot classes include
state variants.

## Consequences

- Consumers still add nothing: the adapter loads with the components.
- Changing Bootstrap's variables (or using a Bootstrap theme) restyles KindlingUI's states consistently.
