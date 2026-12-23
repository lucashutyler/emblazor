# 0015: An exception in an action handler is answered by the action, not the app's error handling

## Context

The runtime needs a JSON answer to restore the previous value and tell the user. An exception a consumer's handler
throws during an action is therefore caught and turned into that answer. The app's exception handling would otherwise
re-execute an error page for a POST that expects JSON, and Development's exception page would answer with HTML. The
cost is that `UseExceptionHandler`, `IExceptionHandler` services and anything hooked into them never see it.

## Decision

Keep catching it. Make it visible to the places failures are normally watched:

- it's logged at `Error` with the form name, which logging providers collect;
- it's added to the request's `Activity` as an exception event, with the activity marked failed, which tracing
  collects;
- the response is a 500, which request metrics count. In Development the message names the exception.

A plain post without JavaScript isn't caught, so the app's error handling applies to it as to any page.

A 400 that Blazor or the server produced before a handler ran is reported as what it was: a refused antiforgery token
(the only one with the `antiforgery` code, which the runtime recovers from), a request over the server's limits, or a
form name the page didn't render.

## Consequences

- Alerting built only on the exception handler middleware doesn't fire for actions; use logs, traces or status codes.
- Exceptions thrown while the page renders, outside a handler, still pass through the app's exception handling first.
