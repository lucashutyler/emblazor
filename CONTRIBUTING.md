# Contributing to Emblazor

Thanks for helping. [CLAUDE.md](CLAUDE.md) is the contributor guide, for people as much as for assistants. Read it
before changing anything: it has the invariants a change can't break, the architecture, the coding conventions, the
testing expectations and the commands to build and test.

## Before you start

- Look for an [issue](https://github.com/lucashutyler/emblazor/issues) covering the change, or open one. The
  [project board](https://github.com/users/lucashutyler/projects/1) shows what's planned and in progress.
- A change that touches an invariant, adds a public parameter or slot, or answers a design question the guide
  doesn't, is discussed on an issue first and recorded in [docs/decisions](docs/decisions).

## Pull requests

- Keep each pull request to one component or one pipeline change.
- Add tests at the level CLAUDE.md describes, run the suites your change affects, and say what you ran.
- Fill in the checklist in the pull request template.

## Security problems

Don't open a public issue. See [SECURITY.md](SECURITY.md).

By contributing you agree that your contribution is licensed under the [MIT License](LICENSE).
