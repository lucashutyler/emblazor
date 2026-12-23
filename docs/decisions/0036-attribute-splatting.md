# 0036: Where unmatched attributes go

## Context

The theming guide said attributes pass to the root element. Fields put them on the input instead, and overwrote a
consumer's `id` and `aria-describedby` there, as `EForm` and `EDialog` did on their roots.

## Decision

- A component whose purpose is one control puts attributes on the control: fields on the input (`placeholder`,
  `inputmode`, `autocomplete` mean nothing on a wrapper), nav links on the `<a>`. Everything else uses the root.
- A consumer's `id` and `aria-describedby` are kept. A field derives its label, hint and error ids from the
  consumer's `id`; descriptions are joined.
- `EDialog` is the exception for `id`: buttons anywhere on the page open it by an id derived from `Name`, and may
  render before the dialog does, so the consumer's `id` goes on the panel.
- An `EForm` submitted by an `EStep` refuses an `id`, for the same reason.
- Children that render no element keep refusing unmatched attributes, which is Blazor's own behavior. Capturing
  them would drop them silently.

## Consequences

The theming guide lists the target of each kind of component.
