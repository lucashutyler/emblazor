# 0047: The browser suite runs on three engines

## Context

The runtime leans on platform features that engines implement differently: popovers, `<dialog>`, clipboard events,
selection and focus. The browser suite only ran on Chromium.

## Decision

`EMBLAZOR_BROWSER` picks `chromium` (the default), `firefox` or `webkit` for the whole suite. CI runs all three.

A test that needs something only Chromium's tools offer says so where it is, and the rest run everywhere:

| Left out on Firefox and WebKit | Why |
|--------------------------------|-----|
| The accessibility-tree check of a toast over a modal dialog | Playwright reads the tree only through Chromium. Clicking the toast is still checked. |
| Two input method composition tests of the document editor | Composition can only be driven through Chromium's DevTools protocol. |
| Script heap size in the performance tests | Only Chromium reports it. The timings are still checked. |
| Measured text box heights in the slide clipboard corpus, to the nearest 5 pixels | Fonts differ by a pixel between engines. |

Safari itself moves between links with Option+Tab, and so does Playwright's WebKit, so tests tab that way to a link.

## Consequences

- Input method behavior on Firefox and Safari is only tested by hand.
- A new test that uses the DevTools protocol calls `TestBrowser.RequireChromium` with its reason.
