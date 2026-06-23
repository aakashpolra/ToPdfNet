# Limitations

ToPdfNet is a report renderer, not a browser engine.

The renderer intentionally does not execute scripts, load remote resources, or
attempt to reproduce browser layout algorithms. Advanced CSS is ignored rather
than treated as an error.

The built-in renderer handles common report structures: text, headings,
paragraphs, lists, tables, simple images, borders, padding, backgrounds, and
basic document metadata.

Use a browser-backed renderer when you need CSS grid, flexbox, full web fonts,
JavaScript execution, exact browser pagination, or screenshot-style webpage
capture.
