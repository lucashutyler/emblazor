# 0045: What the file and clipboard corpus covers, and how files are read

## Context

Issue 112 asks for clipboard, drag-and-drop and file-import fixtures with expected results, run without a browser where
the parser allows it. Issue 115 asks that a sheet show a file's first rows before the whole file is read. 0012 had
already left Excel files out.

## Decision

- **Where the corpus is.** `tests/Emblazor.BrowserTests/Fixtures`. Each fixture has its expected result beside it.
- **Where each part is tested.** The CSV and Markdown readers are pure functions, tested in Node. Reading HTML needs
  `DOMParser`, which Node doesn't have without a package, so HTML is tested in the browser suite, like the wiring.
- **Clipboard payloads are written, not captured.** They follow what each program puts on the clipboard. A payload
  captured from the program replaces the written one under the same name; `Fixtures/clipboard/capture.html` shows what
  a paste holds. A payload keeps `text/plain` and `text/html`, the two formats the tools read.
- **CSV files are read in pieces.** The first 256 KB decide the delimiter and the number of columns, and rows are
  handed over as the rest arrives. The encoding is the byte-order mark's, or decided by the first bytes that aren't
  ASCII: UTF-8 if they are valid UTF-8, otherwise windows-1252. A sheet's own format is JSON and is read whole, since
  reading it in pieces would take a JSON parser of our own.
- **Excel files have no import fixtures.** The `.xlsx` and `.xls` fixtures only check that they are turned away with a
  way forward. Merged cells exist in neither format the sheet opens, and the sheet has none, so no import loses any.

## Consequences

- A file that is valid UTF-8 where it first leaves ASCII and invalid later shows replacement characters there, instead
  of being read as windows-1252 as a whole.
- The written payloads can be wrong about a program in ways only a captured one would show.
