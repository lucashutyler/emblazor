# 0038. The sidebar stays a dialog, and a dialog's title stays an h2

## Context

An audit flagged two pieces of server markup. On a wide screen the persistent sidebar is a closed `<dialog>` that CSS keeps visible, so it can be announced as a dialog. `EDialog` and the confirm dialog title themselves with a fixed `<h2>`.

## Decision

Both stay as they are.

- The same element is the drawer on a narrow screen, where `commandfor` opens it modally without any script. A `<dialog>` can't take a role such as `navigation`, and rendering the sidebar twice would run its components twice and duplicate their ids and form names.
- An open modal dialog makes the rest of the page inert, so its title heads a context of its own and doesn't have to continue the page's outline. `ECard`, which is part of the outline, has `HeadingLevel`.

## Consequences

- On a wide screen some screen readers announce the sidebar as a "Navigation" dialog on the way into its navigation.
- A dialog's title level is not configurable.
