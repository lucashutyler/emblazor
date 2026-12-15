# 0014: The name is Emblazor

## Context

The library was called KindlingUI, with components prefixed `K`. Another team's React design system is called Kindling,
and it turns up in searches for the name. Nothing had been published to NuGet yet, so no application depends on the
old names.

## Decision

The library, its package, its namespaces and its repository are called Emblazor: to emblazon, which is what themes do,
with Blazor in it. Everything that carried the old name or initial follows it:

- Components are prefixed `E` (`EGrid`), and types such as `EmblazorTheme` and `AddEmblazor()` carry the full name.
- In the page, attributes are `data-e-*`, tokens and the Default theme's classes are `--e-*` and `e-*`, and an action's
  fields are `e.*`. The action's request header is `Emblazor-Action`.
- Analyzer rules are numbered `EMB0001` and up.

## Consequences

There are no aliases for the old names. The earlier records use the new ones, so they can be read beside the code.
