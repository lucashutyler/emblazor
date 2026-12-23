# 0002: The action protocol between the runtime and the page

## Context

CLAUDE.md says every server interaction is a POST to the current page through Blazor's named form handling, and
the response is compact JSON. This record pins down the wire format so the runtime and the components agree.

## Decision

**Request.** Each component that has server actions renders a hidden `<form method="post">` with a stable
`@formname` and `<AntiforgeryToken />`. The runtime submits that form with `fetch` as `FormData` and adds the
header `Emblazor-Action: 1`. Field names:

| Field | Meaning |
|-------|---------|
| `_handler` | The form name (Blazor's own field) |
| `e.action` | The action type when a component has several, such as the grid's `update`, `row` and `select` |
| `e.key` | The key of the item acted on |
| `v.{Field}` | A posted value, by the declared field or column name |
| `e.row` | `name:key` for a row action submitted without JavaScript |

**Server.** `AddEmblazor()` registers an `IStartupFilter` that adds `EmblazorActionMiddleware` to the front of the
pipeline. For requests with the header, it buffers the page response, lets Blazor route the POST to the named
form, and the component records an `ActionResponse` on the scoped `EmblazorRequest`. The middleware discards the
page HTML and writes the result as JSON. Data components check `EmblazorRequest.IsAction` and don't enumerate
`Items` or call providers.

**Response.** `application/json`, `Cache-Control: no-store`:

```json
{ "ok": true, "data": { ... }, "region": "<tr>...</tr>", "toasts": [ ... ], "redirect": "/x" }
{ "ok": false, "errors": { "Name": ["..."] } }          // 422: validation
{ "ok": false, "error": "...", "code": "..." }          // 400 bad input or antiforgery, 500 server error
```

`code` is present when the client can do something about the failure: `antiforgery` says the token wasn't accepted, so no
handler ran, and the runtime fetches the page for a fresh token and sends the action once more. An action with no answer
or upload progress for 60 seconds fails, so a control never stays busy for good.

`region` is present only when the component asked for a partial swap; it's the HTML between the constant
`<!--e-region-->` markers in the rendered page, and the client morphs it into the element with the matching
`data-e-id`. A redirect from the handler (`NavigationManager.NavigateTo`) becomes `redirect`, which the client
follows.

**Without JavaScript** the same form posts normally. The component handles it, then redirects back to the page
(post/redirect/get) so a refresh doesn't resubmit, carrying any toasts in a cookie (see 0005).

## Consequences

- Antiforgery is always validated by Blazor; a failure surfaces as a 400 with a readable message.
- Authorization on the page applies to its actions with no extra work.
- Responses are JSON escaped with relaxed escaping: they are never embedded in HTML, and region markup stays
  readable.
