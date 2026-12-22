# 0009: How EMB0001 decides what a handler is and which state is stale

Superseded by [0018](0018-analyzers.md).

## Context

The one rule consumers need to know is that handlers run on a fresh request. The README promises an analyzer
that warns when a handler reads state that isn't rebuilt per request. It has to work on Razor's generated code
and stay quiet on correct code, or people will turn it off.

## Decision

The analyzer looks at classes deriving from `ComponentBase`, including Razor-generated ones.

- **Handlers** are the component's methods passed to `EventCallback.Factory.Create` (as a method group, or called
  from a lambda) when either the callback's argument type comes from Emblazor (`RowUpdate<T>`,
  `FormSubmission`, ...) or the callback is assigned to a parameter of an Emblazor component
  (`AddComponentParameter(n, nameof(EButton.OnClick), ...)`). Plain HTML events and other libraries' components
  aren't checked, because they may run in an interactive render mode where state does persist.
- **Tracked state** is the component's own mutable instance fields and auto-properties, excluding
  `[Parameter]`, `[CascadingParameter]`, `[Inject]`, `[SupplyParameterFromQuery]` and
  `[SupplyParameterFromForm]` members, which are supplied on every request.
- **Per-request writes** are initializers, constructors, `OnInitialized{Async}`, `OnParametersSet{Async}`,
  `SetParametersAsync`, methods those call, and Razor's `BuildRenderTree` (binding).
- EMB0001 is reported when a handler reads tracked state that some other method writes outside those places, or
  that the handler itself increments or compound-assigns (a counter that never gets past one).

## Consequences

- False positives are possible when a field is set by a helper the analyzer can't trace (for example through a
  delegate). Suppress with `#pragma warning disable EMB0001` and a comment on why the value is per-request.
- Lambda handlers that touch fields directly in markup (`OnClick="@(() => count++)"`) aren't checked.
