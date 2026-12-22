# 0021: Columns and menu items register through wrappers, in markup order

## Context

`EColumn`, `ERowAction` and `EMenuItem` register with their parent when they initialize, and the parent renders
after them through a deferred component. Inside a wrapper such as `AuthorizeView`, a child initializes only when the
wrapper renders, which was after the grid had resolved the URL's sort and filters, and after the menu had decided
whether it needed a form. Registration order also isn't markup order: a wrapped child registers after every sibling
of its wrapper.

## Decision

- The deferred component nests itself eight deep. Blazor renders queued components first in, first out, so each
  level runs after one more level of wrappers. Everything stays synchronous.
- A grid puts its columns and row actions into markup order by walking the renderer's component tree. Blazor has no
  public API for that, so Emblazor reads it with `UnsafeAccessor` (`ComponentBase._renderHandle`,
  `RenderHandle._renderer` and `_componentId`, `Renderer.GetCurrentRenderTreeFrames`).
- An `Order` parameter on columns was rejected: consumers would have to number columns because of how Blazor renders.

## Consequences

- A wrapper that renders its content only after awaiting something is still too late, as are more than eight nested
  wrappers.
- A .NET release that renames one of those members breaks grids with two or more columns at once, with a
  `MissingFieldException` or `MissingMethodException`. The tests cover it, so a new target framework can't ship
  without noticing.
