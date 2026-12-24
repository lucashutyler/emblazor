# 0049: The live demo is the hosted gallery, not a playground

Supersedes [0046](0046-playground.md).

## Context

The playground was a GitHub Codespace. A visitor needed a GitHub account, spent their own Codespaces allowance, and
waited minutes for the first start. Most visitors want to click around the components, not edit their source, and the
static preview on GitHub Pages ([0010](0010-static-preview.md)) can't save, search or submit.

## Decision

The Codespace is gone. The gallery runs at https://emblazor.twohuts.com on a server of the maintainer's, behind a
Cloudflare Tunnel, and `tools/live-demo/deploy.sh` publishes it there.

- **Each visitor has their own data.** A cookie with a random id picks a copy of the demo data, in memory
  (`VisitorDataSets`). It is dropped after two idle hours, when its visitor has posted 50 MB, or, longest away first,
  to keep everyone within 500 visitors and 400 MB. Uploaded images are served only to the visitor who added them, so
  the demo can't be used to host files.
- **This is the sample's, not the library's.** The library still keeps nothing per user between requests. These stores
  stand in for a database, which an app would have.
- **The service assumes the app will be broken into.** Its systemd unit gives it a user of its own, no network, nothing
  to write to and no view of other services, and caps its memory, processor and tasks. It listens on a Unix socket, so
  only the tunnel reaches it and it reaches nothing.

## Consequences

- Actions, validation and uploads behave as they do in an app, because it is one.
- A restart or a deploy starts every visitor over.
- The static preview stays: it needs no server of ours, and it links to the live demo.
- Editing a demo's source means running the gallery from a clone.
- Deploys are run by hand, so the live demo can be behind `main`.
