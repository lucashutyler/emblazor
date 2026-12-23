# 0018: Which mistakes get an analyzer, and how EMB0001 and EMB0002 decide

Supersedes [0009](0009-emb0001-handler-state-analyzer.md).

## Context

Some consumer mistakes only fail at run time. An analyzer has to work on Razor's generated code and stay quiet on
correct code, or people will turn it off. It's worth having where the run-time failure is late (only when someone
uses the component) or silent. Where the first render of the page already fails and says what to fix, an
analyzer only repeats that, and it has to guess at what `@if`, loops and `@attributes` will do.

## Decision

Build:

- **EMB0001**, a handler reads state from an earlier request. The page renders and the handler gets a default value.
- **EMB0002**, `@rendermode` on a component that hands Emblazor a handler or data provider. The page renders and
  fails when used.

Don't build:

- **Editable or selectable grid without `Key`:** the first render throws and names `Key`.
- **Two unnamed instances of one action component:** the first render throws and asks for a `Name`. Whether two
  instances exist depends on conditions and on child components, which an analyzer can't see.
- **Action component inside a column or tree template:** the run time has to handle it, by supporting it or by
  failing at render time. Either way an analyzer adds nothing.
- **`@bind-Value` to a member `EForm` can't set:** there's none. `EForm` binds through `ValueChanged`, so
  `@bind-Value` reaches fields and non-public properties as it does in Blazor. A field with neither `ValueChanged`
  nor a public setter fails at render time, where the model's real type is known.

### EMB0001

- **Handlers** are methods of the component, or of its base classes, that are passed to an Emblazor `On...`
  parameter (or to an `EventCallback` with an Emblazor argument type), or to a data provider: one of Emblazor's
  delegate types, or a `Func` returning a task of an Emblazor type. Functions used while rendering don't count.
- A handler's **reads and writes** include those of the methods and properties it calls.
- **State** is the instance fields and auto-properties of the component and its base classes in the same project,
  excluding parameters, cascading parameters, injected services and values supplied from the query or form.
- **Writes** are assignments, increments, indexer and element assignments, and calls to the usual mutating methods
  of a collection or `StringBuilder`, so a `readonly` collection is state too.
- State that `OnInitialized{Async}`, `OnParametersSet{Async}`, `SetParametersAsync` or a method they call writes is
  **loaded per request** and never reported.
- A read is reported when a method outside the handler's calls writes the state, or when the handler builds on the
  value it had (`count++`), unless the handler assigned or cleared it first.

### EMB0002

Reported once for a component whose own class has a render mode attribute.

## Known limits

- Lambdas in markup that touch state directly (`OnClick="@(() => count++)"`), and lambdas used as providers.
- Base classes from a referenced assembly.
- State reached through another object (`model.Tags.Add(...)`), and mutation by extension methods or by methods
  not on the list.
- No flow analysis: an assignment counts as earlier if it comes first in the text, even inside an `if`, and
  anything a per-request method writes counts as loaded, even a constant.
- EMB0002 doesn't see a render mode set on a child component by its parent, or for the whole app.

## Consequences

- A false positive is suppressed with `#pragma warning disable EMB0001` and a comment on why the value is
  per-request.
- The analyzer tests compile real `.razor` components (`tests/Emblazor.Tests/Fixtures/Analyzers`) and run the
  analyzers on the Razor compiler's output.
