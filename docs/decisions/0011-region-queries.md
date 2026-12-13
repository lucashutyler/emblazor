# 0011: State kept in the URL updates one component with a region query

## Context

A paged grid's sort, filter and page, and a stepper's step, live in the query string (0007), so links work
without JavaScript and a URL can be shared. With JavaScript, changing them used Blazor's enhanced navigation:
each keystroke pause in a filter, each sort click and each Next fetched and rendered the whole page (about
100 KB in the gallery) to change one component. That contradicts the promise of small, client-first updates.
On a static host, which ignores the query string, it reloaded the page from scratch and lost what was typed.

These are reads, and CLAUDE.md's action path is for writes: a POST through a named form, during which data
components skip their queries and several components render only what an action needs. A read can't run in that
mode, because the component being read (and anything inside it, such as a form in a step) must render in full.

## Decision

The runtime sends a **region query**: a GET of the page at the new URL, the same request the link would make, with
the header `Kindling-Region: {data-k-id}`. The page renders as for any GET. A component whose id matches wraps its
root in the region markers (`RootOrRegion` on the base class), and the middleware returns
`{ "ok": true, "region": "<div ...>" }` (`Cache-Control: no-store`, `Vary: Kindling-Region`). An id that isn't
shaped like a component id is a 400; one that didn't render is a 404. Redirects come back as `redirect`.

The client morphs the region into the component, so focus, the caret in a filter box and scroll position stay, and
the runtime starts, updates or stops components inside it. Then it records the URL: the grid with
`history.replaceState`, as client-mode grids already do, and the stepper with `history.pushState`, because its
steps are like pages. Blazor's enhanced navigation reloads the page for an entry it didn't create when Back lands on
it, so Back still works. A failed query shows an error toast and puts the previous URL back.

No antiforgery token is involved: the request is a GET that changes nothing, the same as following the link.

## Consequences

- The server still renders the whole page for a region query, as it did for enhanced navigation, but only the
  component crosses the wire and only it changes in the browser.
- Without JavaScript nothing changes: the links and the GET filter form navigate as before.
- In a static preview (0010) a region query can't be answered; it says so, and the URL and the typed text stay.
- Standalone `KPagination` stays a set of links: it pages content the consumer renders elsewhere, so it doesn't
  know which region to ask for.
