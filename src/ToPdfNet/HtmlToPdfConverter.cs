using ToPdfNet.Rendering;

namespace ToPdfNet;

internal static class HtmlToPdfConverter
{
    public static byte[] ConvertHtml(string html, PdfRenderOptions? options = null)
    {
        using var stream = new MemoryStream();
        ConvertHtmlToStream(html, stream, options);
        return stream.ToArray();
    }

    public static void ConvertHtmlToStream(string html, Stream output, PdfRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(output);

        if (!output.CanWrite)
        {
            throw new ArgumentException("The output stream must be writable.", nameof(output));
        }

        var resolvedOptions = (options ?? new PdfRenderOptions()).Validate();
        var renderer = new HtmlReportRenderer(resolvedOptions);
        renderer.Render(html, output);
    }
}
