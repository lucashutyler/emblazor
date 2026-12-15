# 0013: Live saves are change sets, the last save wins, and a heartbeat syncs

## Context

The advanced tools (0012) save as they are edited: the browser applies a change, then posts a small description of it.
Several people may edit one document, a sheet may have millions of rows that no browser holds in full, and a lost
connection must be noticed before much unsaved work builds up. Issue 110 asks for one protocol for all three tools on
top of the action pipeline (0002).

The pipeline today has no ordering: `sendAction` posts whenever it is called, has no timeout (issue 20), and callers
either block or drop input while a post is pending (issue 35). A failure restores the previous value, which an editor
must never do to typed text. A redirect, such as an expired sign-in, comes back as `ok: true` with `redirect`, and
`sendAction` navigates. Failures carry only a message, so an expired antiforgery token and a malformed post are both a
400. Nothing polls. The server keeps nothing between requests (invariant 2), so whatever makes saves repeatable and
visible to other tabs has to live in the request and in what the consumer stores.

## Decision

**What is stored with the document.** Besides its content, written by the library through `ApplyTo`, never by the
consumer's code:

- a **revision**, a counter that goes up by one for each applied change set, including one that only checks something
  out;
- on each row, block and element, the revision that last changed it and the client id of the tab that did;
- a **writer list**: for each of the last 32 (provisional) tabs that saved, its client id, its last applied sequence
  number, the revision that change set got and the targets it dropped;
- a **change log**: the operations of the last 500 change sets or 1 MB (provisional), by revision. A change set over
  64 KB is logged as the ranges it touched, not its operations, and one that only checks something out or in doesn't
  count toward the 500;
- the live **check-outs**: for each, its target, the client id, the editor's name and when it expires.

For a `Workbook`, `TextDocument` or `Deck` held in one value, all of it is inside that value. For a sheet in the
consumer's own `IWorkbookStore` (0012) it goes through the store's header and log members. Two saves at once must not
both take the same revision: a store writes a change set in one transaction, and a one-value document needs `Revision`
in a column used as a concurrency token.

**Three actions** on the component's form, each with the usual token and header, `k.doc` (which must equal the
component's `DocumentId` on this request) and `k.client`, a random id made when the page loads.

*Save.* `k.seq` is this tab's change-set number, `k.since` the last revision it has synced to, `k.from` the revision
it had synced to when the oldest edit in the set was made, and `k.ops` a JSON file part: its length is known before it
is parsed, and it isn't subject to the form reader's per-value limit.

```
k.action=save  k.doc=budget-2027  k.client=Qm3vT0aXk1  k.seq=12  k.since=412  k.from=411
k.ops=[{"op":"cells","sheet":"s1","cells":[["r8f2","c2",1200],["r8f2","c3",{"f":"...","v":1440}]]},
       {"op":"insertRows","sheet":"s1","after":"r8f2","at":52001,"rows":["rk31"]}]
```

```json
{ "ok": true, "data": { "seq": 12, "revision": 416, "checkouts": [], "dropped": [{ "op": 0, "cells": [1], "why": "deleted" }],
    "changes": [{ "revision": 414, "ops": [{ "op": "cells", "sheet": "s1", "cells": [["r2a9", "c2", 80]] }] }] } }
```

*Sync*, the heartbeat: `k.since` only. The answer is the other tabs' change sets after that revision, as a save's
`changes`, and every live check-out, the tab's own marked `mine`. When `k.since` is older than the log, it is `reload`
instead.

```
k.action=sync  k.doc=budget-2027  k.client=Qm3vT0aXk1  k.since=416
```

```json
{ "ok": true, "data": { "revision": 418,
    "checkouts": [{ "sheet": "s1", "row": "r8f2", "col": "c2", "by": "Dana" }], "changes": [
    { "revision": 417, "ops": [{ "op": "insertRows", "sheet": "s1", "after": "r8f2", "at": 52001, "rows": ["rq07"] }] },
    { "revision": 418, "touched": [{ "sheet": "s1", "rows": true }] }] } }
{ "ok": true, "data": { "revision": 9120, "reload": true } }
```

*Range*, the spreadsheet's read: a sheet, a count, and either `k.top`, a row position, or `k.anchor`, a row id to read
around. It is capped at 20,000 cells (provisional). `rev` is the row's last revision.

```
k.action=range  k.doc=budget-2027  k.sheet=s1  k.top=52000  k.count=100
```

```json
{ "ok": true, "data": { "revision": 416, "sheet": "s1", "rowCount": 1048210, "top": 52000,
    "rows": [{ "id": "r8f2", "rev": 416, "cells": { "c1": "Rent", "c2": 1200, "c3": { "f": "...", "v": 1440 } } }] } }
```

**Operations.** Every target is an id (0012); a position, such as `at`, is only a fallback for when the anchor is
gone, and in the log it is the position the server resolved. The starting vocabulary, which each tool's issue
completes: for the spreadsheet `cells` (value or formula with its result, and format), `insertRows`, `deleteRows`, the
column equivalents, `size` and the sheet operations; for the document `setBlock` (a block's whole content),
`insertBlock`, `removeBlock` and `moveBlock`; for the deck the slide and element equivalents, with `setElement` for
geometry; and for all three `checkout` and `checkin`. Uploaded images are referenced, never carried. Inserts name the
ids they create, so applying one twice changes nothing.

Operations that only make sense together share a `group` number, and the server applies all of a group or drops all of
it, whether the reason is a deleted target, a check-out or a guard. Splitting a paragraph, joining two and moving
cells are groups: half of one would lose or repeat text. A group never spans change sets. A move too large for one is
sent as a copy, and the source is cleared only once the whole copy has been accepted.

**Check-out and check-in.** Two people don't type in one cell at the same time. Opening a cell's editor checks the
cell out with a `checkout` operation, sent without the batching pause, and closing it checks it in: the commit and its
`checkin` travel in one change set, and Escape sends the `checkin` alone. The editor opens at once and doesn't wait
for the answer. A value typed and committed within 500 ms (provisional) is only a save, so quick data entry makes no
extra requests.

- While a cell is checked out, the server skips everyone else's changes to its content, and deleting its row, column
  or sheet, and names them in `dropped` as `checked-out`. Other tabs show the cell as taken, with the editor's name
  when there is one, and don't open it. They learn of it at their next sync, so two people can still open one cell
  within those seconds: the first `checkout` to reach the server gets it, and the other's editor becomes read-only,
  says who has it, and keeps what was typed there to copy. A recalculated formula result
  skipped this way is left out of `dropped`, since nobody typed it.
- A check-out is a lease of 45 s on the server's clock, renewed every 15 s by repeating the operation (provisional).
  Renewing stops after 60 s without a keystroke, when the tab is hidden and when the connection is lost, so nobody can
  hold a cell by walking away. Leaving the page checks in if the last post gets through, and otherwise the lease runs
  out.
- An editor whose lease ran out stays open. Its commit goes in a change set of its own with `k.guard=1` and, as
  `k.from`, the revision the tab had when the editor opened, so it is kept only if nobody changed that row meanwhile.
- `KPresentation` checks out the element being edited by the same rules. It saves while the check-out is held, and
  checks in on leaving.

**Paragraphs** in `KDocumentEditor` (and headings, list items and every other block) are checked out like cells, with
these differences:

- Clicking into a paragraph to read it doesn't take it; the first change does. The check-out is held while the caret
  stays there, through as many saves as that takes, and is checked in when the caret leaves.
- When the lease runs out after 60 s without a keystroke, the text is normally saved already. The paragraph shows
  other people's changes again, and the next keystroke checks it out again.
- A paragraph someone else has is marked with their name and can be read, selected and copied, but not typed in,
  deleted or moved.
- Enter splits a paragraph: the new one is checked out by the same tab in the change set that creates it, and the old
  one is checked in.
- An edit that reaches into other paragraphs (joining two with Backspace, deleting or pasting over a selection,
  replacing all) checks out every one of them first and waits for the answer. If any is taken, nothing changes and the
  editor says which.

The name is the component's optional `EditorName`, read on the server for each request and never taken from the post.

**The last save wins** everywhere else, by unit: a cell's content, a cell's format, a row's or column's size, a
block's content, an element's geometry, each other property of an element, and an item's place in its order. A block
is replaced whole: an offset into text someone else has changed would corrupt it, so `KDocumentEditor`'s blocks must
stay small. A delete beats an edit: an operation whose target no longer exists is skipped and named in `dropped`, and
the editor tells the user which edits weren't kept. A malformed change set is refused whole. A cell nobody has checked
out is simply overwritten, by a later edit, a paste or a fill. There is no conflict response, no base revision and no
prompt.

**Batching.** A shared save queue (`core/save-queue.js`) collects operations as edits are applied. It sends after a
pause in editing (provisionally 1 s), at the latest 5 s after the first unsent edit, and when the page is hidden. Only
one request is in flight. Operations made meanwhile go into the next change set, where successive edits of the same
unit merge. The operations, `k.seq` and `k.from` of the set in flight are frozen, so a retry changes nothing but
`k.since` and `k.guard`. An edit over the cap (provisionally 1 MB), such as a large paste or an import, is split into
several change sets. There are no snapshots: a million rows can't travel in one request, and nothing is left that
needs one.

**Retries apply once.** Inside `ApplyTo`, a change set whose client is in the writer list with a sequence number at or
past `k.seq` is a duplicate: nothing is applied, and the answer carries the revision and the `dropped` it got the
first time, the changes since `k.since` and the live check-outs. So after a lost response, a retry doesn't write again
over what someone else saved in between. A retry of a set that never arrived is a first arrival, and wins like any
save. A client that isn't in the list but sends a `k.seq` above 1 has been pushed out of it, so the server can't tell
whether this is a retry and treats the set as guarded.

**Old edits don't overwrite.** A change set, first attempt or retry, whose oldest edit is more than 30 s old
(provisional) when it is sent, after a disconnection or a laptop's sleep, carries `k.guard=1`. The server then applies
an operation only where the row, block or element hasn't changed since `k.from`, or was last changed by this same tab.
The comparison is with `k.from`, not `k.since`: a reconnecting tab syncs before it saves, so by then `k.since` is past
the very changes the guard looks for. The rest are skipped and named in `dropped`; the server's version stands there,
and the editor lists the edits that weren't kept, with their content, until the user dismisses the list. That is the
whole merge. If the set is refused, all of it is listed and the stored version is loaded.

**Seeing other people's edits.** While the page is visible the tab syncs every 5 s (provisional); a save counts as a
sync. The browser applies each change to what it has cached, and skips it for a range it read at that revision or
later. It remembers the revision of its own last save of each unit: a change from an earlier revision doesn't replace
it, and nothing replaces a unit with an unsaved edit or the text in an open editor. `touched` drops the cached ranges
it names; `reload` drops them all, and the view is read again around its anchor row. Unsaved edits survive both, since
they are addressed by id. Someone else's edit therefore shows after their save pause, one heartbeat and a request: a
few seconds, typically, and never as they type (0012).

**Undo** is per tab and is sent as an ordinary change set. A step is skipped, with a notice, for any unit someone else
has changed since the edit it would undo.

**Losing the connection.** Editors are the exception to "restore the previous value": a change set that fails stays
queued and the document stays as typed. What bounds the damage is stopping new edits early.

- A sync times out after 5 s and a save after 10 s without upload progress (provisional). A timeout, a network error
  or a 5xx shows a warning at once, in a `role="status"` element, and is retried immediately, then with backoff (1 s
  doubling to 30 s) and when the browser comes back online.
- The editor becomes read-only when a second sync in a row fails, or when edits have been unsaved for 15 s
  (provisional) with no save succeeding in that time, whichever comes first. The second rule doesn't depend on
  heartbeats, so a server that answers syncs but is slow or failing on saves stops editing just the same. Counting
  from the last successful save keeps a large paste, sent as many change sets, from locking a healthy editor.
- Read-only keeps everything: the queue, and the text in an open editor, which stays visible and is committed on
  recovery if its target still exists.
- A hidden tab doesn't sync, since browsers throttle its timers. When a tab becomes visible, or a timer fires much
  later than it was due, as after sleep, editing waits for one successful sync.
- Recovery is a successful sync and an empty queue. Then editing resumes.
- The root's state is `saved`, `unsaved`, `saving`, `retrying` or `disconnected` (the attribute's name follows issue
  48). Saves and syncs don't toast.

An expired antiforgery token is retried after the transport fetches a fresh one (issue 20). A 400 or 422 is never
retried: the queue stops, says why, and offers to load the stored version or download a copy, so the edits behind the
refused set aren't stranded. A response without `data.revision` isn't a save, and a redirect isn't followed while
changes are unsaved. `beforeunload` warns, link clicks that would navigate ask first, and leaving anyway sends a last
`keepalive` post if it can: browsers cap its size, and edits waiting behind a request in flight can't be sent before
it is answered, so those are lost if the warning is dismissed. Unsent changes aren't kept in browser storage.

**The consumer's side.** `OnSave` receives `WorkbookChanges`, `TextDocumentChanges` or `DeckChanges`. A small sheet in
one column:

```csharp
private async Task SaveAsync(WorkbookChanges changes)
{
    var budget = await Db.Budgets.FindAsync(Id);
    if (budget is null || budget.Locked)
    {
        changes.Reject("This budget is locked.");
        return;
    }

    var workbook = Workbook.Load(budget.Content);
    if (changes.ApplyTo(workbook))
    {
        budget.Content = workbook.ToArray();
        budget.Revision = workbook.Revision;
        await Db.SaveChangesAsync();
    }
}
```

A large sheet in the consumer's store: `await changes.ApplyToAsync(new BudgetSheetStore(Db, Id));`, which reads and
writes only the rows the change set names. `ApplyTo` returns true when something must be stored. It is the only way to
accept a change set: a handler that calls neither it nor `Reject` (a 422 with the message) fails the save.
`Operations` is readable, for auditing or refusing. Check-outs arrive through `OnSave` too, so a handler that rejects
a locked budget refuses them as well, and the user finds out before typing much. A failed concurrency check needs no
code: the exception becomes a 500, the queue retries, and the retry applies or is answered as a duplicate.
`DocumentProvider` serves `range`, `sync` and `load`; `save` doesn't call it.

**Untrusted input.** Before the handler runs: antiforgery, `k.doc` against `DocumentId`, the shapes of the ids,
numbers and revisions, the payload's length against the cap before it is parsed, then a strict parse into typed
operations, where an unknown operation or property refuses the whole set, and each tool's limits on counts and text
length. A range read's count is clamped. Inside `ApplyTo`: that each target exists. A read-only component renders no
save action, and still syncs.

## Consequences

- A lost response, a timed-out request that did arrive and a double delivery all end as one applied change set. A tab
  pushed out of the writer list by 32 other writers is guarded instead, which can drop an edit and say so but not
  overwrite someone else's. Only a tab's very first change set escapes that.
- The last save wins by arrival at the server, not by when a key was pressed. Edits younger than 30 s can overwrite a
  newer one that arrived first; older ones can't.
- A cell that stays open for more than half a second costs a write to check out, one every 15 s, and one to check in.
  For a one-value document each of those rewrites the value. Issue 111 budgets that too.
- Every open tab posts every 5 s, and every action renders the page (the middleware buffers it), with a store or
  document read on top. For a one-value document that read is the whole value. This is the cost of having no push
  channel, and issue 111 has to budget it. Heartbeats also keep a sliding sign-in alive while a tab is visible.
- Unsaved work is bounded at about 15 s of editing, apart from a large paste still being sent, and a disconnected
  editor is read-only until it recovers.
- The pipeline changes first: failures gain a `code` (0002 is extended, not replaced), `sendAction` gets a timeout,
  token recovery (issue 20), `keepalive` and a way not to follow a redirect, and the middleware stops reporting a
  redirected action as `ok` for saves.
- In a static preview (0010) saves are optimistic, and there is no heartbeat.
- Fields and grid cells keep their behavior. The queue's shape, one request in flight and the newest state waiting, is
  what issue 35 needs, but adopting it there is that issue's decision.
- Issue 110's spike should show a burst arriving as a few ordered posts, a dropped response retried without a second
  application, a second tab receiving the first one's edit, two tabs opening one cell and only one getting it, a
  paragraph join dropped whole when one half is taken, an abandoned check-out running out, an old edit losing to a
  newer one after the tab has synced, and editing stopping when saves time out.

## As built

What building it settled, added or changed:

- **Every read syncs.** `range` posts `k.since` and its answer carries `changes`, `checkouts` and `reload` like a
  sync's, so rows are never shown next to a change they already contain. The server reads again when a save lands in
  between, up to three times, then answers 503.
- **More actions.** `aggregate` answers a total over a range too large to load, `load` the whole of a document or deck
  too large to embed, and `image` takes an uploaded image and answers its `source`.
- **Formula results** are an operation of their own, `results`. They overwrite nothing anyone typed and aren't an edit
  for undo or the guard.
- **Resolved positions.** The log's `insertRows` and `deleteRows` carry the position the server applied them at.
- **`touched`** lists the sheets a large change set touched, not ranges. A document or deck is only marked as touched, and
  read again.
- **Reasons in `dropped`** are `deleted`, `checked-out`, `changed`, `group` and `limit`.
- **Deleting a column or a sheet** is refused while anyone else has one of its cells checked out, as deleting a row is.
- **Check-outs** travel as strings naming the target, and a change set that holds nothing else isn't logged.
- **Moving a block** doesn't count as changing it, so a paragraph can be moved and edited at once.
- **A tab that becomes visible** pauses editing only when its last sync is at least five seconds old.
- **Units in a deck** are each property of an element, a slide's notes and its background. An element is checked out at
  its first change and given back when it is deselected or the focus leaves the tool.
- **What doesn't fit one change set** is sent as several, undo included, and then a group can't be all or nothing. A
  move that large saves the copy first, and empties where it came from only once that has been accepted.
- **Posts go to the page the document was opened on**, with that page's form handler, also after enhanced navigation has
  replaced it. That is when the last save is sent.
- **Uploaded images** are PNG, JPEG, GIF, WebP or AVIF, never SVG, which can carry script.
