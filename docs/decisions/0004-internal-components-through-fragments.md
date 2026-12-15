# 0004: Internal components render through fragments on the base class

## Context

Several building blocks (the asset emitter, the hidden action form, deferred data loading, region markers) are
components, but they're implementation details and shouldn't be public API. Razor only discovers public
components as tags, so an `internal` component can't be written as `<ActionForm />` in a `.razor` file.

## Decision

`EmblazorComponentBase` exposes them as `private protected` `RenderFragment` members (`EmblazorAssetsFragment`,
`ActionFormFragment(...)`, `DeferredFragment(...)`, `RegionFragment(...)`). Each builds the internal component with
`RenderTreeBuilder.OpenComponent<T>()`. Component markup writes `@ActionFormFragment(FormName, HandleActionAsync, "EButton")`.

## Consequences

- The public surface stays small: consumers can't take a dependency on these pieces.
- Every component inherits `EmblazorComponentBase`, which also provides `Theme`, `Strings`, slot class merging
  and stable form-name derivation.
