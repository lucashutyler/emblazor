# 0031: One vocabulary for slots, state attributes and theme hooks

## Context

The same part was called different names from one component to the next (`Content`, `Body` and `Panel`; `Close` and
`Dismiss`; `Chevron`, `Caret` and `Toggle`), shared field parts were copied into nine records, buttons inside other
components were styled three ways, and themes selected on internal `data-e-*` attributes. Nothing is released, so
names can still change.

## Decision

### Slot names

| Name | Means |
|------|-------|
| `Root` | The component's outer element |
| `Header`, `Body`, `Footer` | The three regions of a container (a grid's table sections are `Head` and `Body`) |
| `Panel` | A surface that is shown and hidden: a dialog's box, a tab's, step's or accordion item's content |
| `Popup` | A surface floating beside its trigger. A second popup in a component is named for what it is (`ColumnPicker`, `Tooltip`) |
| `Content` | The wrapper that groups text beside an icon or a button |
| `Label` | Text that names a control or an item. A radio group's legend is its `Label` |
| `Title`, `Description` | A container's heading, and the text under it |
| `Heading` | A label over a group of items |
| `Hint`, `Error`, `Status` | Help under a field, a message about what failed, and live-region text |
| `Input` | A field's native control. Another element the same component can render is named for the element (`Textarea`, `Select`) |
| `Trigger` | What opens something, prefixed when the component has more than one (`GroupTrigger`, `SidebarTrigger`) |
| `Chevron` | A disclosure indicator |
| `List`, `Item` | A list and its entries, unless ARIA gives them a role name (`Listbox`, `Option`, `Tab`) |
| `Close` | Closes or dismisses a surface |
| `Remove` | Takes one item out of a set |

A part that only one component has is named for what it holds.

### Variants

A variant is a flat slot named after the enum member (`ButtonClasses.Danger` for `ButtonVariant.Danger`), and the
record has a public method from the enum to the slot (`Variant`, `Size`, `Level`). `Danger` is a look an author gives a
destructive control; `Error` is how severe a message is, beside `Info`, `Success` and `Warning`. Something a component
knows only as a layout choice is a state attribute, not a slot (`data-orientation`).

### Shared parts

`EmblazorTheme.Field` holds the parts every field has. A field's own record leaves them unset, and sets one only where
that field differs; a set slot replaces the shared one.

A button inside another component that looks like a button is composed from `Theme.Button` (root, variant, size),
followed by the component's own slot, which only adds. Icon-only close and remove buttons, editor toolbar toggles and
navigation links have their own look.

### State attributes

| Attribute | Rule |
|-----------|------|
| `data-state` | One phase of the element's own lifecycle (`editing`, `pending`, `saving`, `saved`, `uploading`, `loading`, `invalid`, `current`, ...) |
| `data-pending` | A button or form, which has no other phase, is waiting for the server |
| `data-selected` | Chosen by the user, on the element a theme styles. ARIA repeats it (`aria-selected`) where the role allows; where ARIA sits on that same element, it may stand alone |
| `aria-current` | The current location |
| `data-active` | Contains the current page, or is under the pointer or keyboard |
| `disabled`, `aria-disabled`, `data-disabled` | A native control; an element that can't be disabled natively; the root of a composite field |
| `data-invalid` | On a field or cell whose value was refused |
| `data-variant`, `data-level`, `data-orientation`, `data-align`, `data-command`, `data-actions` | Which variant, severity, layout, column alignment or editor command; whether a card header has actions |

### Theme hooks

A theme's public styling surface is its slot classes, the state attributes above, `data-e="<component>"` on a component's
root and `data-e-glyph` on a text glyph an icon can replace. Every other `data-e-*` attribute belongs to the runtime and
may change. A built-in theme's slot classes never select on one: a part a theme needs is a slot. A stylesheet that ships
in the package (`themes/*.css`, `emblazor.css`) is versioned with the markup and may use them.

## Consequences

- Renamed: dialog and accordion `Content` to `Panel`; menu `Content`, `Label` and `Caret` to `Popup`, `Heading` and
  `Chevron`; tooltip `Content` to `Popup`; nav menu `Text` and `GroupSummary` to `Label` and `GroupTrigger`; app shell
  `MenuButton` to `SidebarTrigger`; tree `Toggle` to `Chevron`; breadcrumbs `Text` to `Label`; stepper `Text` to
  `Content`; alert `Dismiss` to `Close`; toast `Message` to `Description`; radio group `Legend` and `Options` to `Label`
  and `List`; select `Select` to `Input`; grid `Error` to `LoadError`.
- `ButtonClasses.Icon` and `RadioGroupClasses.Horizontal` are gone.
- A new component takes its names from the table.
