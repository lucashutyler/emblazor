# 0001: Target .NET 10 (LTS) and add .NET 11 when the SDK supports it

## Context

Static SSR with named form handling (`@formname`), `[SupplyParameterFromForm]`, enhanced navigation and
`NavigationManager.NotFound` are mature in .NET 10, the current LTS. .NET 11 adds improvements we may want to use,
but many consumers stay on LTS releases.

## Decision

- `net10.0` is the minimum and is always built.
- `Directory.Build.props` adds `net11.0` to `KindlingTargetFrameworks` when the installed SDK is 11.0 or later, so
  contributors on a .NET 10 SDK can still build and test everything.
- .NET 11-only APIs are used behind `#if NET11_0_OR_GREATER`, and only where they make a real difference.
  The `net10.0` build must offer the same features, even if implemented less elegantly.
- `global.json` pins a .NET 10 feature band with `rollForward: latestMajor`.

## Consequences

- The package carries `lib/net10.0` and, when packed with a .NET 11 SDK, `lib/net11.0`. CI installs both SDKs so
  released packages always include both.
- Tools that run during the build (the Tailwind manifest generator) target `net10.0` only.
