# 0042: Autocomplete over whole objects, and no multi-select

## Context

A posted value is a string. `EAutocomplete` wrote a complex value with `ToString()`, which nothing could read back,
and it had a text selector (`OptionText`) but no value selector.

## Decision

`OptionValue` gives the key a value posts as. A posted key binds the option, or current value, that has it. A server
search has no list on the next request, so it also needs `FindValue`, which gets the object for a key. A type that
can't be parsed and has no `OptionValue` fails at render time.

A field whose value is the key itself (`TValue` of `int` or `string`, with `OptionText`) needs neither, and stays the
simpler choice when the page doesn't need the object.

**Multi-select is declined.** It's a different widget rather than a flag on this one: chosen values shown as
removable chips, several values posted under one name, a different keyboard and announcement pattern, and new slots in
every theme. `EAutocomplete<TValue>` would also have to bind a collection through a parameter typed for one value. For
now, a page adds one value at a time from an autocomplete to its own list, or uses a grid with multiple selection. A
separate component can be designed when there's a need for it.

## Consequences

- With `OptionValue`, `Options` (or `FindValue`) must be loaded on action requests, as `Options` already must.
- Under nullable reference types a field bound to `Product?` has selectors that receive `Product?`, so they need `!`,
  although they're only ever given a value.
