# 0049: There is no editable playground

Supersedes [0046](0046-playground.md).

## Context

The playground was a GitHub Codespace. A visitor needed a GitHub account, spent their own Codespaces allowance, and
waited minutes for the first start. Most visitors want to click around the components, not edit their source, and the
other ways to offer editing are still ruled out for the reasons in 0046.

## Decision

The Codespace is gone: its configuration, the links to it, and the gallery's handling of its forwarded headers. To
edit a demo, run the gallery from a clone.

## Consequences

- The gallery on GitHub Pages is a static preview ([0010](0010-static-preview.md)), so trying the parts that need a
  server means running the gallery locally until it is hosted on a server.
- Every demo still shows its source.
