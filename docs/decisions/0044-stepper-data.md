# 0044: A stepper carries its data encrypted in the URL

## Context

A stepper's step lives in the URL and the server keeps nothing between requests, so what earlier steps collected has
to travel with each request. Pages did it by hand: a query parameter per answer, read back on each step.

## Decision

`EStepper.Data` is an object the stepper serializes (System.Text.Json), protects with ASP.NET Core Data Protection and
puts in `?{Name}.data=` when a step's form is valid, as it moves to the next step. On each request it restores the
object's public settable properties before the steps render. The protection is bound to the stepper, the page and the
signed-in user.

The URL, because Back, Next and the step links are plain links (they work without JavaScript and with the browser's
back button); hidden form fields would be lost by every one of them. Encrypted, so answers don't sit readable in
history and server logs, and can't be edited.

Declined: server or session state (invariant 2), a cookie (shared by every tab), and browser storage (nothing works
without JavaScript).

## Consequences

- A URL has limited room. Past 4,000 characters of data the stepper throws; carry keys rather than records.
- A link with data opens only for the same user, while the Data Protection keys last. Otherwise the object stays as
  the page made it. Several servers have to share keys, as antiforgery already requires.
- Data isn't validation: a step can be reached by URL with nothing collected, so the final handler validates
  everything it uses.
- Without `Data`, a stepper behaves as before and `OnValidSubmit` navigates.
