# 0032: The Default theme has its own stylesheet

## Context

`emblazor.css` held both the structural rules every theme needs and the whole Default theme, and was linked under every
theme. A Bootstrap app in light mode on a dark system got `color-scheme: dark` and the Default dark tokens on `:root`,
along with some 2,900 lines of rules it never used.

## Decision

`emblazor.css` holds only structural rules. The Default theme's tokens and `e-*` rules are in `themes/default.css`,
which `EmblazorThemes.Default` names in its stylesheets. `EmblazorTheme.Stylesheet` becomes `Stylesheets`, a list, so a
theme derived from Default keeps its look while adding its own file. This supersedes what
[0006](0006-theme-adapter-stylesheets.md) says about the single `Stylesheet` property.

`EmblazorAssets` links, once per page, the stylesheets of every theme that renders there. The toast region and confirm
dialog template are rendered by the first component and take its theme.

Token declarations keep zero specificity (`:where()`), so an app's `:root` override applies wherever its stylesheet
sits.

## Consequences

- A framework-theme page gets no Default tokens or `color-scheme`, unless it also renders Default components.
- An app that used `--e-*` tokens in its own CSS under a framework theme now links `themes/default.css` itself, as the
  gallery does.
