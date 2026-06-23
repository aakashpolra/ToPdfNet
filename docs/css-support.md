# CSS Support

ToPdfNet supports a report-oriented subset of HTML and CSS.

## Supported

- Inline `style` attributes.
- Stylesheet rules supplied through `PdfRenderOptions.Stylesheet` or the CLI
  `--stylesheet` option.
- Simple stylesheet rules using tag, `.class`, and `#id` selectors.
- `font-size`, `font-weight`, `font-style`, and `text-decoration`.
- `color` and `background-color`.
- `margin`, `margin-top`, `margin-right`, `margin-bottom`, and `margin-left`.
- `padding`, `padding-top`, `padding-right`, `padding-bottom`, and `padding-left`.
- `border`, `border-width`, and `border-color`.
- `text-align`.
- `width` on table cells when simple fixed values are used.

## Supported Units

- `pt`
- `px`
- `in`
- `cm`
- `mm`
- unitless numbers, treated as points

## Unsupported

- JavaScript.
- CSS embedded in `<style>` elements. Pass CSS through `Stylesheet` or
  `--stylesheet`.
- Flexbox, grid, transforms, animations, filters, and media queries.
- Descendant selectors and complex selector specificity.
- External network asset loading.
- Browser-perfect pagination.
