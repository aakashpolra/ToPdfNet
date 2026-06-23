namespace ToPdfNet;

/// <summary>
/// Convenience entry points for converting HTML to PDF.
/// </summary>
public static class ToPdf
{
    /// <summary>
    /// Converts an HTML string into PDF bytes.
    /// </summary>
    /// <param name="html">The HTML fragment or document to render.</param>
    /// <param name="options">Optional rendering settings.</param>
    /// <returns>The generated PDF bytes.</returns>
    public static byte[] FromHtml(string html, PdfRenderOptions? options = null) =>
        HtmlToPdfConverter.ConvertHtml(html, options);

    /// <summary>
    /// Reads an HTML file and converts it into PDF bytes.
    /// </summary>
    /// <param name="filePath">Path to the HTML file.</param>
    /// <param name="options">Optional rendering settings.</param>
    /// <returns>The generated PDF bytes.</returns>
    public static byte[] FromHtmlFile(string filePath, PdfRenderOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var fullPath = Path.GetFullPath(filePath);
        var html = File.ReadAllText(fullPath);
        var resolvedOptions = WithBaseUriFromFile(options, fullPath);
        return FromHtml(html, resolvedOptions);
    }

    /// <summary>
    /// Reads HTML from a stream and converts it into PDF bytes.
    /// </summary>
    /// <param name="stream">Readable stream containing UTF-8 HTML.</param>
    /// <param name="options">Optional rendering settings.</param>
    /// <returns>The generated PDF bytes.</returns>
    public static byte[] FromHtmlStream(Stream stream, PdfRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
        {
            throw new ArgumentException("The HTML stream must be readable.", nameof(stream));
        }

        using var reader = new StreamReader(stream, leaveOpen: true);
        return FromHtml(reader.ReadToEnd(), options);
    }

    private static PdfRenderOptions WithBaseUriFromFile(PdfRenderOptions? options, string fullPath)
    {
        var resolved = options?.Clone() ?? new PdfRenderOptions();
        if (resolved.BaseUri is not null)
        {
            return resolved;
        }

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            resolved.BaseUri = new Uri(directory.EndsWith(Path.DirectorySeparatorChar)
                ? directory
                : directory + Path.DirectorySeparatorChar);
        }

        return resolved;
    }
}
