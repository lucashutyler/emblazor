# Releasing

1. Set `VersionPrefix` in `Directory.Build.props` to the version, and merge that to `main`.
2. Tag a commit on `main`: `v1.2.3`, or `v1.2.3-preview.1` for a preview. Push the tag.

The [release workflow](../.github/workflows/release.yml) checks the tag against `VersionPrefix` and `main`, builds,
tests, smoke-tests the package, publishes it to nuget.org and creates the GitHub release. It then opens a pull request
that adds the release to `CHANGELOG.md` and, for a stable version, moves the analyzer rules from
`AnalyzerReleases.Unshipped.md` to `Shipped.md`. CI doesn't start on a pull request the workflow opened; close and
reopen it to run the checks.

After the first stable release, set `PackageValidationBaselineVersion` in `Emblazor.csproj` to it, so that packing
fails on a breaking change.

## One-time setup

On nuget.org, under your username, **Trusted Publishing**, add a policy:

| Field | Value |
|---|---|
| Repository Owner | `lucashutyler` |
| Repository | `emblazor` |
| Workflow File | `release.yml` |
| Environment | `nuget` |

On GitHub:

- Add a `nuget` environment secret named `NUGET_USER` holding your nuget.org profile name (not your email address).
- Delete the old `NUGET_API_KEY` secret, and revoke that key on nuget.org.
- Under Settings, Actions, General, allow GitHub Actions to create pull requests.
