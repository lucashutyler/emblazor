# 0048: A chart is drawn twice, for wide and for narrow containers

## Context

A chart is an SVG that scales with its container, and its text scales along. A layout made for 640 pixels had 8 pixel
labels in a 400 pixel tile. The server doesn't know the width, and larger text needs a different layout: other margins,
and labels rotated or thinned so they don't overlap.

## Decision

The server draws two layouts, 640 and 360 units wide, and a container query shows the one that fits. In between, the
stylesheet only ever makes text smaller than the layout planned for, which can't cause an overlap.

Laying the chart out again in the browser was rejected. It would need a second copy of the layout code in JavaScript,
would move the page as it loads, and would leave narrow charts unreadable without JavaScript.

## Consequences

- Labels are about 10 to 16 pixels at any width from 300 up, with or without JavaScript.
- A chart's marks are in the page twice. The hidden drawing is `display: none`, so assistive technology and the
  keyboard meet one. The data table is there once.
- `Height` is the height at 640 pixels. Narrow charts are taller for their width.
- A theme's `AxisLabel` must not set a font size in pixels or rem, which would undo the scaling.
