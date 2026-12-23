# Security policy

## Reporting a vulnerability

Please don't report security problems in public issues, discussions or pull requests.

Use GitHub's private vulnerability reporting: open the repository's
[Security tab](https://github.com/lucashutyler/emblazor/security) and choose **Report a vulnerability**. Include the
version or commit, what an attacker can do, and the steps or a small page that reproduces it.

You'll get a reply on the report, and the fix and advisory are prepared there before anything is made public.

## Supported versions

Emblazor is pre-release. Fixes go into the latest version only.

## What the library is responsible for

Emblazor treats posted values as untrusted input, requires antiforgery on every action, ignores posted values for
read-only fields and HTML-encodes what it renders. A way around any of these is a vulnerability.

Authorization belongs to your app: `[Authorize]` on a page applies to its actions too, and your handlers must check
that the current user may change the item whose key was posted.
