# 0011: State kept in the URL updates one component with a region query

## Context

A paged grid's sort, filter and page, a stepper's step and a paged list's page live in the query string (0007), so
links work without JavaScript and a URL can be shared. With JavaScript, changing them used Blazor's enhanced
navigation: each keystroke pause in a filter, each sort click and each Next fetched and rendered the whole page
(about 100 KB in the gallery) to change one component. That contradicts the promise of small, client-first updates.
On a static host, which ignores the query string, it reloaded the page from scratch and lost what was typed.

These are reads, and CLAUDE.md's action path is for writes: a POST through a named form, during which data
components skip their queries and several components render only what an action needs. A read can't run in that
mode, because the component being read (and anything inside it, such as a form in a step) must render in full.

## Decision

The runtime sends a **region query**: a GET of the page at the new URL, the same request the link would make, with
the header `Emblazor-Region` listing the `data-e-id`s it wants, separated by spaces (at most 8). The page renders
as for any GET. Each component whose id is listed wraps its root in markers named by that id (`RootOrRegion` on the
base class), and the middleware returns `{ "ok": true, "regions": { "egrid-paged": "<div ...>" } }`
(`Cache-Control: no-store`, `Vary: Emblazor-Region`). A list that isn't made of component ids is a 400; an id that
didn't render is a 404. Redirects come back as `redirect`.

The client morphs each region into its component, so focus, the caret in a filter box and scroll position stay, and
the runtime starts, updates or stops components inside it. Then it records the URL: grids and pagers with
`history.replaceState`, as client-mode grids already do, and the stepper with `history.pushState`, because its
steps are like pages. Blazor's enhanced navigation reloads the page for an entry it didn't create when Back lands on
it, so Back still works. A failed query shows an error toast and puts the previous URL back.

Content the consumer renders isn't a component, so it goes in an `ERegion` (a plain `<div>` with a page-unique
`Name`). `EPagination.Target` names it: a page link fetches the region, and the pager too when it's outside the
region. A region updates the pagers inside it, so only one pager outside a region may target it; a second fails at
render time with a message saying so. `ERegion` has no classes record: it has no look of its own, and `Class` and
other attributes pass through to its `<div>`.

No antiforgery token is involved: the request is a GET that changes nothing, the same as following the link.

## Consequences

- The server still renders the whole page for a region query, as it did for enhanced navigation, but only the
  requested components cross the wire and only they change in the browser.
- Without JavaScript nothing changes: the links and the GET filter form navigate as before.
- In a static preview (0010) a region query can't be answered; it says so, and the URL and the typed text stay.
- An `EPagination` without a `Target` is still a set of links that enhanced navigation follows.
