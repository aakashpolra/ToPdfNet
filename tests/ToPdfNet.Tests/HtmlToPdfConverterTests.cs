using UglyToad.PdfPig;

namespace ToPdfNet.Tests;

public sealed class HtmlToPdfConverterTests
{
    [Fact]
    public void ConvertHtml_RendersReadablePdfText()
    {
        var pdf = ToPdf.FromHtml("""
            <h1>Invoice INV-1001</h1>
            <p><strong>Customer:</strong> Contoso Ltd</p>
            <table>
              <tr><th>Description</th><th>Amount</th></tr>
              <tr><td>Managed PDF generation</td><td>$250.00</td></tr>
            </table>
            """);

        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().Select(page => page.Text));

        Assert.True(pdf.AsSpan(0, 4).SequenceEqual("%PDF"u8));
        Assert.Contains("Invoice INV-1001", text);
        Assert.Contains("Contoso Ltd", text);
        Assert.Contains("Managed PDF generation", text);
    }

    [Fact]
    public void ConvertHtmlToStream_LeavesOutputStreamOpen()
    {
        using var stream = new MemoryStream();
        stream.Write("<p>Open stream check</p>"u8);
        stream.Position = 0;

        var pdf = ToPdf.FromHtmlStream(stream);

        Assert.True(stream.CanRead);
        Assert.True(pdf.Length > 0);
        stream.WriteByte(0);
    }

    [Fact]
    public void ConvertHtml_WritesPdfMetadata()
    {
        var options = new PdfRenderOptions
        {
            Title = "Quarterly Report",
            Author = "Finance Team",
            Subject = "Revenue",
            Keywords = "report,finance"
        };

        var pdf = ToPdf.FromHtml("<p>Metadata test</p>", options);

        using var document = PdfDocument.Open(pdf);
        Assert.Equal("Quarterly Report", document.Information.Title);
        Assert.Equal("Finance Team", document.Information.Author);
        Assert.Equal("Revenue", document.Information.Subject);
        Assert.Equal("report,finance", document.Information.Keywords);
    }

    [Fact]
    public void ConvertHtml_HandlesMalformedHtmlAndInlineCss()
    {
        var pdf = ToPdf.FromHtml("""
            <h2 style="color:#003366">Malformed report
            <p style="font-weight:bold">Still renders
            <ul><li>First<li>Second</ul>
            """);

        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().Select(page => page.Text));

        Assert.Contains("Malformed report", text);
        Assert.Contains("Still renders", text);
        Assert.Contains("First", text);
        Assert.Contains("Second", text);
    }

    [Fact]
    public void ConvertHtml_AppliesStylesheetAndPaginatesLongReports()
    {
        var rows = string.Join("", Enumerable.Range(1, 120).Select(index =>
            $"<tr><td>Line item {index}</td><td>{index * 3}</td></tr>"));

        var pdf = ToPdf.FromHtml($"""
            <h1 class="title">Long Report</h1>
            <table>{rows}</table>
            """,
            new PdfRenderOptions
            {
                Stylesheet = ".title { color: #224488; } td { padding: 3pt; border: 1pt solid #dddddd; }"
            });

        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().Select(page => page.Text));

        Assert.True(document.NumberOfPages > 1);
        Assert.Contains("Long Report", text);
        Assert.Contains("Line item 120", text);
    }

    [Fact]
    public void ConvertHtml_RendersAltTextWhenImageCannotBeLoaded()
    {
        var pdf = ToPdf.FromHtml("""<p>Before</p><img src="missing.png" alt="Missing image"><p>After</p>""");

        using var document = PdfDocument.Open(pdf);
        var text = string.Join(" ", document.GetPages().Select(page => page.Text));

        Assert.Contains("Before", text);
        Assert.Contains("Missing image", text);
        Assert.Contains("After", text);
    }

    [Fact]
    public void ConvertHtml_RejectsInvalidOptions()
    {
        var options = new PdfRenderOptions
        {
            Margin = new PdfMargin(500, 500, 500, 500)
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => ToPdf.FromHtml("<p>bad options</p>", options));
    }

    [Fact]
    public void FromHtmlFile_RendersCvWithRelativeImageAndComplexCss()
    {
        var directory = Directory.CreateTempSubdirectory("topdf-cv-");
        try
        {
            var imagePath = Path.Combine(directory.FullName, "avatar.png");
            File.WriteAllBytes(imagePath, Convert.FromBase64String(OnePixelJpegBase64));

            var htmlPath = Path.Combine(directory.FullName, "cv.html");
            File.WriteAllText(htmlPath, """
                <section class="cv">
                  <img src="avatar.png" alt="Avatar missing" style="width: 32pt; margin-bottom: 8pt">
                  <h1>Priya Shah</h1>
                  <p class="headline">Principal Software Engineer</p>
                  <div class="summary">Builds managed .NET platforms, PDF workflows, and reliable reporting systems.</div>
                  <h2>Experience</h2>
                  <table>
                    <tr><th>Company</th><th>Impact</th></tr>
                    <tr><td>Northwind Systems</td><td>Led cross-platform document generation for financial reports.</td></tr>
                    <tr><td>Fabrikam Cloud</td><td>Reduced report rendering failures across Linux and Windows services.</td></tr>
                  </table>
                  <h2>Skills</h2>
                  <ul><li>C# and .NET</li><li>Distributed systems</li><li>PDF reporting</li></ul>
                </section>
                """);

            var pdf = ToPdf.FromHtmlFile(htmlPath, new PdfRenderOptions
            {
                Title = "Priya Shah CV",
                Stylesheet = """
                    .cv { color: #222222; }
                    .headline { color: #1f4e79; font-size: 14pt; font-weight: bold; }
                    .summary { margin: 8pt 0 12pt 0; padding: 6pt; background-color: #f0f4f8; }
                    table { margin-top: 6pt; }
                    th { background-color: #e5eaf0; }
                    td, th { padding: 5pt; border: 1pt solid #cfd8e3; }
                    """
            });

            using var document = PdfDocument.Open(pdf);
            var text = ExtractText(document);

            Assert.Contains("Priya Shah", text);
            Assert.Contains("Principal Software Engineer", text);
            Assert.Contains("Northwind Systems", text);
            Assert.Contains("PDF reporting", text);
            Assert.DoesNotContain("Avatar missing", text);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void FromHtmlStream_RendersAnalyticsReportWithChartGraphicAndDenseTables()
    {
        var rows = string.Join("", Enumerable.Range(1, 18).Select(month =>
            $"<tr><td>2026-{month:00}</td><td>{1200 + month * 41}</td><td>{98 - month % 7}%</td><td>{month % 3 + 1}</td></tr>"));
        var chartDataUri = $"data:image/jpeg;base64,{OnePixelJpegBase64}";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($"""
            <article id="report">
              <h1>Operations Performance Report</h1>
              <p class="lead">Executive summary for managed rendering, queue health, and delivery accuracy.</p>
              <img src="{chartDataUri}" alt="Chart failed" style="width: 48pt; margin: 4pt 0 8pt 0">
              <h2>Service Metrics</h2>
              <table class="metrics">
                <tr><th>Month</th><th>Documents</th><th>SLA</th><th>Incidents</th></tr>
                {rows}
              </table>
              <h2>Highlights</h2>
              <ul>
                <li>Linux and Windows workers completed the same report templates.</li>
                <li>Generated PDFs include charts, summaries, tables, and styled callouts.</li>
                <li>Rendering remained deterministic for finance review packs.</li>
              </ul>
            </article>
            """));

        var pdf = ToPdf.FromHtmlStream(stream, new PdfRenderOptions
        {
            Title = "Operations Performance Report",
            Stylesheet = """
                #report { color: #1f2933; }
                .lead { font-size: 13pt; color: #334e68; }
                .metrics { border: 1pt solid #bcccdc; }
                th { background-color: #d9e2ec; color: #102a43; font-weight: bold; }
                td, th { padding: 4pt; border: 1pt solid #bcccdc; }
                li { margin-bottom: 2pt; }
                """
        });

        using var document = PdfDocument.Open(pdf);
        var text = ExtractText(document);

        Assert.True(pdf.Length > 1_000);
        Assert.Contains("Operations Performance Report", text);
        Assert.Contains("Service Metrics", text);
        Assert.Contains("2026-18", text);
        Assert.Contains("finance review packs", text);
        Assert.DoesNotContain("Chart failed", text);
    }

    private static string ExtractText(PdfDocument document) =>
        string.Join(" ", document.GetPages().Select(page => page.Text));

    private const string OnePixelJpegBase64 =
        "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAP//////////////////////////////////////////////////////////////////////////////////////2wBDAf//////////////////////////////////////////////////////////////////////////////////////wAARCAABAAEDASIAAhEBAxEB/8QAFQABAQAAAAAAAAAAAAAAAAAAAAX/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oADAMBAAIQAxAAAAH/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oACAEBAAEFAqf/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oACAEDAQE/ASP/xAAUEQEAAAAAAAAAAAAAAAAAAAAA/9oACAECAQE/ASP/xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oACAEBAAY/Ap//xAAUEAEAAAAAAAAAAAAAAAAAAAAA/9oACAEBAAE/IR//2gAMAwEAAgADAAAAEP/EABQRAQAAAAAAAAAAAAAAAAAAABD/2gAIAQMBAT8QH//EABQRAQAAAAAAAAAAAAAAAAAAABD/2gAIAQIBAT8QH//EABQQAQAAAAAAAAAAAAAAAAAAABD/2gAIAQEAAT8QH//Z";
}
