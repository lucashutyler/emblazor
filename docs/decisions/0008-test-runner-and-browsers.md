# 0008: Microsoft.Testing.Platform, and a configurable Chromium for browser tests

## Context

The .NET 10 SDK runs `dotnet test` through Microsoft.Testing.Platform (MTP) when `global.json` opts in, and VSTest
mode is being phased out. Playwright pins a specific Chromium build per release, which isn't always installed on
a contributor's machine.

## Decision

- `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`. Test projects use xUnit v3 as an
  executable (`OutputType=Exe`) with no `Microsoft.NET.Test.Sdk` or VSTest adapter. Run suites with
  `dotnet test --project tests/<Project>`.
- Browser tests launch the Chromium that Playwright installs by default. Setting `KINDLING_CHROMIUM` to a
  browser executable overrides it, for machines where the pinned build isn't available.
- Browser tests host the sample app in-process with `WebApplicationFactory` on a real Kestrel port.

## Consequences

- CI runs `pwsh tests/KindlingUI.BrowserTests/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium`
  before the browser suite and doesn't set `KINDLING_CHROMIUM`.
