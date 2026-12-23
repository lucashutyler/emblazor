# 0010: A static preview answers actions in the browser

## Context

The gallery is published to GitHub Pages as static files. Everything the runtime does in the browser works
there, but every action POST gets a 405, so editing a grid cell or a field showed "Something went wrong on the
server" and put the old value back. That reads as a broken library, not as a preview without a server. Other
consumers can want the same thing: a design review or docs site exported from their Emblazor pages.

Detecting a static host from the failed POST (a 405, say) was rejected: a misconfigured real server would then
make unsaved changes look saved.

## Decision

`EmblazorOptions.StaticPreview` is an explicit opt-in. It renders `data-e-static-preview` on the toast region, and
while that's present `sendAction` sends no request. Each call site says whether its action is optimistic, meaning
the page already shows the change and the server only confirms it:

- Optimistic: grid cell edits and selection, tree selection, field and autocomplete saves, chip removal and
  uploads. They succeed as though saved, and the first one on a page shows an info toast saying nothing is saved
  and the change lasts until a reload.
- Not optimistic, because their result comes from the server: autocomplete search, lazy tree branches, grid row
  actions, button and menu actions, and form submits. They fail with a warning that the action needs a server,
  through each component's usual failure path, so input is kept and nothing claims to be saved.

A link that only changes the query string, and that no component handles, says that it needs a server too: a static
host would answer with the page as it is.

Both messages are `EmblazorStrings`, so they can be localized.

## Consequences

- The gallery on GitHub Pages lets visitors edit, select, remove and upload, and says plainly what it can't do.
- A new action call site has to decide whether it's optimistic. Leaving the option out is the safe default: the
  action reports that it needs a server.
- Blazor's enhanced navigation also needs a response header that a static host can't send. That's Blazor's, so
  the page opts out with `data-enhance-nav="false"` on its body, and the option's documentation says so.
- Never enabled in an app with a server: changes would look saved and be lost. The option's documentation says so.
