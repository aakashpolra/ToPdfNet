namespace ToPdfNet;

/// <summary>
/// Rendering options for HTML to PDF conversion.
/// </summary>
public sealed class PdfRenderOptions
{
    /// <summary>
    /// Gets or sets the PDF page size. The default is A4.
    /// </summary>
    public PdfPageSize PageSize { get; set; } = PdfPageSize.A4;

    /// <summary>
    /// Gets or sets the page margin. The default is 0.5 inch on every side.
    /// </summary>
    public PdfMargin Margin { get; set; } = PdfMargin.FromInches(0.5);

    /// <summary>
    /// Gets or sets the default font family. The default maps to the packaged Segoe WP font resolver.
    /// </summary>
    public string DefaultFontFamily { get; set; } = "Segoe WP";

    /// <summary>
    /// Gets or sets the default font size in points.
    /// </summary>
    public double DefaultFontSize { get; set; } = 11;

    /// <summary>
    /// Gets or sets optional CSS stylesheet text. Tag, class, and id selectors are supported.
    /// </summary>
    public string? Stylesheet { get; set; }

    /// <summary>
    /// Gets or sets a base URI used to resolve local image paths.
    /// </summary>
    public Uri? BaseUri { get; set; }

    /// <summary>
    /// Gets or sets the PDF title metadata.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Gets or sets the PDF author metadata.
    /// </summary>
    public string? Author { get; set; }

    /// <summary>
    /// Gets or sets the PDF subject metadata.
    /// </summary>
    public string? Subject { get; set; }

    /// <summary>
    /// Gets or sets the PDF keywords metadata.
    /// </summary>
    public string? Keywords { get; set; }

    /// <summary>
    /// Creates a copy of the current options.
    /// </summary>
    public PdfRenderOptions Clone() => new()
    {
        PageSize = PageSize,
        Margin = Margin,
        DefaultFontFamily = DefaultFontFamily,
        DefaultFontSize = DefaultFontSize,
        Stylesheet = Stylesheet,
        BaseUri = BaseUri,
        Title = Title,
        Author = Author,
        Subject = Subject,
        Keywords = Keywords
    };

    internal PdfRenderOptions Validate()
    {
        if (PageSize.Width <= 0 || PageSize.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(PageSize), "Page size dimensions must be greater than zero.");
        }

        if (Margin.Left < 0 || Margin.Top < 0 || Margin.Right < 0 || Margin.Bottom < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Margin), "Margins cannot be negative.");
        }

        if (Margin.Left + Margin.Right >= PageSize.Width || Margin.Top + Margin.Bottom >= PageSize.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(Margin), "Margins must leave drawable page area.");
        }

        if (DefaultFontSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DefaultFontSize), "Default font size must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(DefaultFontFamily))
        {
            throw new ArgumentException("Default font family is required.", nameof(DefaultFontFamily));
        }

        if (BaseUri is not null && !BaseUri.IsAbsoluteUri)
        {
            throw new ArgumentException("BaseUri must be absolute when provided.", nameof(BaseUri));
        }

        return this;
    }
}

/// <summary>
/// Defines a PDF page size in points.
/// </summary>
public readonly record struct PdfPageSize(double Width, double Height)
{
    /// <summary>
    /// A4 page size in points.
    /// </summary>
    public static PdfPageSize A4 { get; } = new(595.275590551, 841.88976378);

    /// <summary>
    /// US Letter page size in points.
    /// </summary>
    public static PdfPageSize Letter { get; } = new(612, 792);

    /// <summary>
    /// Creates a page size from inch measurements.
    /// </summary>
    public static PdfPageSize FromInches(double width, double height) => new(width * 72, height * 72);

    /// <summary>
    /// Creates a page size from millimetre measurements.
    /// </summary>
    public static PdfPageSize FromMillimeters(double width, double height) => new(width * 72 / 25.4, height * 72 / 25.4);
}

/// <summary>
/// Defines page margins in points.
/// </summary>
public readonly record struct PdfMargin(double Top, double Right, double Bottom, double Left)
{
    /// <summary>
    /// Creates equal margins in points.
    /// </summary>
    public static PdfMargin FromPoints(double value) => new(value, value, value, value);

    /// <summary>
    /// Creates equal margins in inches.
    /// </summary>
    public static PdfMargin FromInches(double value) => FromPoints(value * 72);

    /// <summary>
    /// Creates equal margins in millimetres.
    /// </summary>
    public static PdfMargin FromMillimeters(double value) => FromPoints(value * 72 / 25.4);
}
