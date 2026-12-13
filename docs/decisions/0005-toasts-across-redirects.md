# 0005: Toasts survive a redirect in a short-lived cookie

## Context

`KindlingToasts` lets any handler raise a notification. With JavaScript, toasts ride along in the action's JSON
response. Without JavaScript, a successful plain form post redirects back to the page (post/redirect/get), and
the toast would be lost with the request that raised it. CLAUDE.md forbids per-user server state, so the toast
can't be parked on the server.

## Decision

When a request ends with pending toasts and a redirect, they're written to a cookie named
`kindling-toasts`: the app's base path, `SameSite=Lax`, one minute, at most five toasts. The next full page
render reads the cookie, renders the toasts into the toast region as HTML (visible without JavaScript), and
deletes the cookie. The cookie isn't `HttpOnly`, because when the redirect is followed by enhanced navigation
the runtime reads, clears and shows it on the client instead.

## Consequences

- Toasts appear after a no-JS post, and after a handler that redirects.
- An action that redirects puts its toasts in the cookie, not in its JSON. Showing them before navigating
  doesn't work: enhanced navigation replaces the toast region with the next page's, so they'd vanish at once.
- The cookie only holds message text the server produced; it's rendered with Razor's encoding like any other
  value. A tampered cookie can only show the tamperer their own text.
