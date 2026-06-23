# Usage

Install the package, import the `ToPdfNet` namespace, and call `ToPdf`.
ToPdfNet is intended for single-file, report-style HTML that should convert to
PDF without Chromium, wkhtmltopdf, native binaries, or browser automation.

```csharp
using ToPdfNet;

var options = new PdfRenderOptions
{
    Title = "Monthly Report",
    Author = "Reporting Service",
    Margin = PdfMargin.FromInches(0.5),
    Stylesheet = "table { border: 1pt solid #cccccc; } th { background-color: #eeeeee; }"
};

byte[] pdf = ToPdf.FromHtml(html, options);
```

For file and stream inputs:

```csharp
byte[] fromFile = ToPdf.FromHtmlFile("report.html");

using var htmlStream = File.OpenRead("report.html");
byte[] fromStream = ToPdf.FromHtmlStream(htmlStream);
```

`FromHtmlFile` automatically sets a file base URI when no `BaseUri` is supplied,
which lets relative image paths resolve next to the input HTML file.

The package targets `net8.0` and `net10.0`. Existing .NET 8 applications can use
the `net8.0` asset while they migrate. New applications should prefer the newest
supported .NET runtime available in their environment.
