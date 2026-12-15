# 0003: EForm is not generic; generic components need an explicit type with method-group handlers

## Context

Razor infers a generic component's type parameter from its attributes, but it can't infer it through a method
group passed to an `EventCallback<T>` whose `T` mentions the type parameter. `<EForm Model="Input"
OnValidSubmit="Save">` with `EForm<TModel>` and `EventCallback<FormSubmission<TModel>>` fails with CS1503
("cannot convert from 'method group'"). Blazor's own `EditForm` is non-generic for the same reason.

## Decision

- `EForm` takes `object Model` and raises `EventCallback<FormSubmission>`. `FormSubmission.AddError` takes an
  expression for the field (`AddError(() => Input.Email, "...")`), so errors stay strongly typed without the
  form being generic.
- Components that must be generic (`EGrid<TItem>`) keep their typed callbacks (`RowUpdate<TItem>`). When a
  handler is a method group, the page sets the type explicitly: `<EGrid TItem="Person" ...>`. The README and
  gallery examples do this.
- New components prefer callback argument types that don't depend on the component's type parameter when that
  keeps the API natural.

## Consequences

- `FormSubmission.Model` is `object`; handlers usually use their own strongly typed field instead.
- Examples with lambdas (`OnRowUpdated="u => SaveAsync(u)"`) infer fine, but method groups are the common case,
  so docs always show `TItem`.
