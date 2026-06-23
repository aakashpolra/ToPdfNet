using System.Text.RegularExpressions;
using HtmlAgilityPack;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using ToPdfNet;

namespace ToPdfNet.Rendering;

internal sealed partial class HtmlReportRenderer
{
    private static readonly object FontResolverLock = new();
    private static bool _fontResolverConfigured;

    private readonly PdfRenderOptions _options;
    private readonly CssStylesheet _stylesheet;
    private readonly RenderStyle _baseStyle;
    private readonly PdfDocument _document = new();
    private PdfPage _page = null!;
    private XGraphics _graphics = null!;
    private double _cursorY;

    public HtmlReportRenderer(PdfRenderOptions options)
    {
        _options = options;
        _stylesheet = CssStylesheet.Parse(options.Stylesheet);
        _baseStyle = new RenderStyle(options.DefaultFontFamily, options.DefaultFontSize);
    }

    public void Render(string html, Stream output)
    {
        ConfigureFonts();
        ConfigureMetadata();
        AddPage();

        var document = new HtmlDocument
        {
            OptionAutoCloseOnEnd = true,
            OptionFixNestedTags = true
        };
        document.LoadHtml(html);

        var body = document.DocumentNode.SelectSingleNode("//body") ?? document.DocumentNode;
        RenderChildren(body, _baseStyle);

        _graphics.Dispose();
        _document.Save(output, closeStream: false);
    }

    private static void ConfigureFonts()
    {
        if (_fontResolverConfigured)
        {
            return;
        }

        lock (FontResolverLock)
        {
            if (_fontResolverConfigured)
            {
                return;
            }

            if (GlobalFontSettings.FontResolver is null && GlobalFontSettings.FallbackFontResolver is null)
            {
                GlobalFontSettings.FallbackFontResolver = new PortableFontResolver();
            }

            _fontResolverConfigured = true;
        }
    }

    private void ConfigureMetadata()
    {
        _document.Info.Title = _options.Title ?? string.Empty;
        _document.Info.Author = _options.Author ?? string.Empty;
        _document.Info.Subject = _options.Subject ?? string.Empty;
        _document.Info.Keywords = _options.Keywords ?? string.Empty;
        _document.Info.Creator = "ToPdfNet";
    }

    private void AddPage()
    {
        _graphics?.Dispose();
        _page = _document.AddPage();
        _page.Width = XUnit.FromPoint(_options.PageSize.Width);
        _page.Height = XUnit.FromPoint(_options.PageSize.Height);
        _graphics = XGraphics.FromPdfPage(_page);
        _cursorY = _options.Margin.Top;
    }

    private double ContentLeft => _options.Margin.Left;
    private double ContentRight => _options.PageSize.Width - _options.Margin.Right;
    private double ContentWidth => ContentRight - ContentLeft;
    private double ContentBottom => _options.PageSize.Height - _options.Margin.Bottom;

    private void RenderChildren(HtmlNode node, RenderStyle inherited)
    {
        foreach (var child in node.ChildNodes)
        {
            RenderNode(child, inherited);
        }
    }

    private void RenderNode(HtmlNode node, RenderStyle inherited)
    {
        if (node.NodeType == HtmlNodeType.Comment)
        {
            return;
        }

        if (node.NodeType == HtmlNodeType.Text)
        {
            var text = NormalizeText(HtmlEntity.DeEntitize(node.InnerText));
            if (!string.IsNullOrWhiteSpace(text))
            {
                RenderInlineRuns([new TextRun(text, inherited)]);
                AddVerticalSpace(inherited.FontSize * 0.35);
            }

            return;
        }

        if (node.NodeType != HtmlNodeType.Element)
        {
            return;
        }

        var tag = node.Name.ToLowerInvariant();
        if (tag is "script" or "style" or "head" or "meta" or "link")
        {
            return;
        }

        var style = _stylesheet.Resolve(node, inherited);
        switch (tag)
        {
            case "html":
            case "body":
                RenderChildren(node, style);
                break;
            case "br":
                AddVerticalSpace(LineHeight(style));
                break;
            case "ul":
                RenderList(node, style, ordered: false);
                break;
            case "ol":
                RenderList(node, style, ordered: true);
                break;
            case "table":
                RenderTable(node, style);
                break;
            case "img":
                RenderImage(node, style);
                break;
            case "p":
            case "div":
            case "section":
            case "article":
            case "header":
            case "footer":
            case "main":
            case "h1":
            case "h2":
            case "h3":
            case "h4":
            case "h5":
            case "h6":
            case "blockquote":
                RenderBlock(node, style);
                break;
            default:
                RenderBlock(node, style);
                break;
        }
    }

    private void RenderBlock(HtmlNode node, RenderStyle style)
    {
        AddVerticalSpace(style.Margin.Top);

        var runs = CollectInlineRuns(node, style);
        if (runs.Count > 0)
        {
            RenderBackground(style, ContentLeft + style.Margin.Left, _cursorY, ContentWidth - style.Margin.Left - style.Margin.Right, EstimateInlineHeight(runs, ContentWidth));
            RenderInlineRuns(runs, ContentLeft + style.Margin.Left + style.Padding.Left, ContentWidth - style.Margin.Left - style.Margin.Right - style.Padding.Left - style.Padding.Right);
            foreach (var child in node.ChildNodes.Where(IsBlockElement))
            {
                RenderNode(child, style);
            }
        }
        else
        {
            RenderChildren(node, style);
        }

        AddVerticalSpace(style.Margin.Bottom);
    }

    private void RenderList(HtmlNode node, RenderStyle style, bool ordered)
    {
        AddVerticalSpace(style.Margin.Top);
        var index = 1;
        foreach (var item in node.Elements("li"))
        {
            var itemStyle = _stylesheet.Resolve(item, style);
            var marker = ordered ? $"{index}." : "-";
            index++;

            var markerFont = CreateFont(itemStyle);
            var markerWidth = _graphics.MeasureString(marker, markerFont).Width + 8;
            var x = ContentLeft + itemStyle.Margin.Left;
            var width = ContentWidth - markerWidth - itemStyle.Margin.Left - itemStyle.Margin.Right;
            EnsureSpace(LineHeight(itemStyle));
            _graphics.DrawString(marker, markerFont, new XSolidBrush(itemStyle.Color), new XPoint(x, _cursorY + BaselineOffset(itemStyle)));
            RenderInlineRuns(CollectInlineRuns(item, itemStyle), x + markerWidth, width);
            AddVerticalSpace(2);
        }

        AddVerticalSpace(style.Margin.Bottom);
    }

    private void RenderTable(HtmlNode node, RenderStyle style)
    {
        AddVerticalSpace(style.Margin.Top);

        var rows = node.Descendants("tr").ToList();
        if (rows.Count == 0)
        {
            return;
        }

        var columnCount = rows.Max(row => row.Elements("th").Concat(row.Elements("td")).Count());
        if (columnCount == 0)
        {
            return;
        }

        var tableX = ContentLeft + style.Margin.Left;
        var tableWidth = ContentWidth - style.Margin.Left - style.Margin.Right;
        var defaultColumnWidth = tableWidth / columnCount;

        foreach (var row in rows)
        {
            var cells = row.Elements("th").Concat(row.Elements("td")).ToList();
            var cellModels = cells.Select((cell, index) =>
            {
                var cellStyle = _stylesheet.Resolve(cell, style);
                cellStyle.ApplyElementDefaults(cell.Name.ToLowerInvariant());
                var width = cellStyle.Width is > 0 ? Math.Min(cellStyle.Width.Value, tableWidth) : defaultColumnWidth;
                var lines = WrapText(NormalizeText(HtmlEntity.DeEntitize(cell.InnerText)), CreateFont(cellStyle), width - cellStyle.Padding.Left - cellStyle.Padding.Right - 2);
                var height = Math.Max(LineHeight(cellStyle), lines.Count * LineHeight(cellStyle)) + cellStyle.Padding.Top + cellStyle.Padding.Bottom;
                return new TableCell(cell, cellStyle, lines, width, height, index);
            }).ToList();

            if (cellModels.Count == 0)
            {
                continue;
            }

            var rowHeight = cellModels.Max(cell => cell.Height);
            EnsureSpace(rowHeight);

            var x = tableX;
            foreach (var cell in cellModels)
            {
                var width = cell.Index == columnCount - 1 ? tableX + tableWidth - x : cell.Width;
                DrawCell(cell, x, _cursorY, width, rowHeight);
                x += width;
            }

            _cursorY += rowHeight;
        }

        AddVerticalSpace(style.Margin.Bottom);
    }

    private void DrawCell(TableCell cell, double x, double y, double width, double height)
    {
        if (cell.Style.BackgroundColor is { } background)
        {
            _graphics.DrawRectangle(new XSolidBrush(background), x, y, width, height);
        }

        if (cell.Style.BorderWidth > 0)
        {
            _graphics.DrawRectangle(new XPen(cell.Style.BorderColor, cell.Style.BorderWidth), x, y, width, height);
        }

        var font = CreateFont(cell.Style);
        var brush = new XSolidBrush(cell.Style.Color);
        var textY = y + cell.Style.Padding.Top;
        foreach (var line in cell.Lines)
        {
            _graphics.DrawString(line, font, brush, new XPoint(x + cell.Style.Padding.Left, textY + BaselineOffset(cell.Style)));
            textY += LineHeight(cell.Style);
        }
    }

    private void RenderImage(HtmlNode node, RenderStyle style)
    {
        var src = node.GetAttributeValue("src", string.Empty);
        if (string.IsNullOrWhiteSpace(src))
        {
            return;
        }

        try
        {
            using var imageStream = OpenImageStream(src);
            if (imageStream is null)
            {
                RenderAltText(node, style);
                return;
            }

            using var image = XImage.FromStream(imageStream);
            var width = style.Width ?? CssLength.Parse(node.GetAttributeValue("width", null), style.FontSize) ?? Math.Min(image.PointWidth, ContentWidth);
            width = Math.Min(width, ContentWidth);
            var height = image.PointHeight * width / image.PointWidth;
            EnsureSpace(height);
            _graphics.DrawImage(image, ContentLeft + style.Margin.Left, _cursorY, width, height);
            _cursorY += height + style.Margin.Bottom;
        }
        catch (InvalidOperationException)
        {
            RenderAltText(node, style);
        }
        catch (IOException)
        {
            RenderAltText(node, style);
        }
    }

    private Stream? OpenImageStream(string src)
    {
        if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var comma = src.IndexOf(',', StringComparison.Ordinal);
            if (comma < 0 || !src[..comma].Contains(";base64", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return new MemoryStream(Convert.FromBase64String(src[(comma + 1)..]));
        }

        if (Uri.TryCreate(src, UriKind.Absolute, out var absolute))
        {
            if (!absolute.IsFile)
            {
                return null;
            }

            return File.OpenRead(absolute.LocalPath);
        }

        if (_options.BaseUri is null || !_options.BaseUri.IsFile)
        {
            return null;
        }

        var resolved = new Uri(_options.BaseUri, src);
        return resolved.IsFile ? File.OpenRead(resolved.LocalPath) : null;
    }

    private void RenderAltText(HtmlNode node, RenderStyle style)
    {
        var alt = node.GetAttributeValue("alt", string.Empty);
        if (!string.IsNullOrWhiteSpace(alt))
        {
            RenderInlineRuns([new TextRun(alt, style)]);
        }
    }

    private IReadOnlyList<TextRun> CollectInlineRuns(HtmlNode node, RenderStyle inherited)
    {
        var runs = new List<TextRun>();
        CollectInlineRuns(node, inherited, runs);
        return runs;
    }

    private void CollectInlineRuns(HtmlNode node, RenderStyle inherited, List<TextRun> runs)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child.NodeType == HtmlNodeType.Text)
            {
                var text = NormalizeText(HtmlEntity.DeEntitize(child.InnerText));
                if (!string.IsNullOrWhiteSpace(text))
                {
                    runs.Add(new TextRun(text, inherited));
                }

                continue;
            }

            if (child.NodeType != HtmlNodeType.Element)
            {
                continue;
            }

            var tag = child.Name.ToLowerInvariant();
            if (tag == "br")
            {
                runs.Add(TextRun.LineBreak(inherited));
                continue;
            }

            if (IsBlockTag(tag))
            {
                continue;
            }

            var style = _stylesheet.Resolve(child, inherited);
            CollectInlineRuns(child, style, runs);
        }
    }

    private void RenderInlineRuns(IReadOnlyList<TextRun> runs) => RenderInlineRuns(runs, ContentLeft, ContentWidth);

    private void RenderInlineRuns(IReadOnlyList<TextRun> runs, double startX, double width)
    {
        if (runs.Count == 0 || width <= 0)
        {
            return;
        }

        var x = startX;
        var lineY = _cursorY;
        var lineHeight = runs.Max(run => LineHeight(run.Style));
        EnsureSpace(lineHeight);

        foreach (var run in runs)
        {
            if (run.IsLineBreak)
            {
                x = startX;
                lineY += lineHeight;
                _cursorY = lineY;
                EnsureSpace(lineHeight);
                continue;
            }

            var font = CreateFont(run.Style);
            var brush = new XSolidBrush(run.Style.Color);
            foreach (var segment in SplitWords(run.Text))
            {
                var measured = _graphics.MeasureString(segment, font);
                if (x > startX && x + measured.Width > startX + width)
                {
                    x = startX;
                    lineY += lineHeight;
                    _cursorY = lineY;
                    EnsureSpace(lineHeight);
                }

                _graphics.DrawString(segment, font, brush, new XPoint(x, lineY + BaselineOffset(run.Style)));
                if (run.Style.Underline)
                {
                    var underlineY = lineY + BaselineOffset(run.Style) + 1.5;
                    _graphics.DrawLine(new XPen(run.Style.Color, 0.5), x, underlineY, x + measured.Width, underlineY);
                }

                x += measured.Width;
            }
        }

        _cursorY = lineY + lineHeight;
    }

    private IReadOnlyList<string> WrapText(string text, XFont font, double width)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var segment in SplitWords(text))
        {
            var candidate = current.Length == 0 ? segment.TrimStart() : current + segment;
            if (current.Length > 0 && _graphics.MeasureString(candidate, font).Width > width)
            {
                lines.Add(current.TrimEnd());
                current = segment.TrimStart();
            }
            else
            {
                current = candidate;
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
        {
            lines.Add(current.TrimEnd());
        }

        return lines.Count == 0 ? [string.Empty] : lines;
    }

    private void RenderBackground(RenderStyle style, double x, double y, double width, double height)
    {
        if (style.BackgroundColor is { } background && width > 0 && height > 0)
        {
            _graphics.DrawRectangle(new XSolidBrush(background), x, y, width, height);
        }
    }

    private void EnsureSpace(double height)
    {
        if (_cursorY + height <= ContentBottom)
        {
            return;
        }

        AddPage();
    }

    private void AddVerticalSpace(double value)
    {
        if (value <= 0)
        {
            return;
        }

        EnsureSpace(value);
        _cursorY += value;
    }

    private XFont CreateFont(RenderStyle style)
    {
        var fontStyle = style.Bold && style.Italic
            ? XFontStyleEx.BoldItalic
            : style.Bold
                ? XFontStyleEx.Bold
                : style.Italic
                    ? XFontStyleEx.Italic
                    : XFontStyleEx.Regular;

        return new XFont(style.FontFamily, style.FontSize, fontStyle);
    }

    private static double LineHeight(RenderStyle style) => style.FontSize * 1.35;

    private static double BaselineOffset(RenderStyle style) => style.FontSize;

    private double EstimateInlineHeight(IReadOnlyList<TextRun> runs, double width)
    {
        if (runs.Count == 0)
        {
            return 0;
        }

        var lineCount = Math.Max(1, runs.Sum(run => Math.Max(1, run.Text.Length)) / Math.Max(20, (int)(width / 5)));
        return lineCount * runs.Max(run => LineHeight(run.Style));
    }

    private static IReadOnlyList<string> SplitWords(string text)
    {
        var matches = WordRegex().Matches(text);
        return matches.Select(match => match.Value).ToArray();
    }

    private static string NormalizeText(string text) => WhiteSpaceRegex().Replace(text, " ");

    private static bool IsBlockElement(HtmlNode node) => node.NodeType == HtmlNodeType.Element && IsBlockTag(node.Name.ToLowerInvariant());

    private static bool IsBlockTag(string tag) => tag is
        "address" or "article" or "aside" or "blockquote" or "div" or "footer" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or
        "header" or "hr" or "img" or "li" or "main" or "nav" or "ol" or "p" or "section" or "table" or "ul";

    [GeneratedRegex(@"\S+\s*")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpaceRegex();

    private sealed record TextRun(string Text, RenderStyle Style, bool IsLineBreak = false)
    {
        public static TextRun LineBreak(RenderStyle style) => new(string.Empty, style, IsLineBreak: true);
    }

    private sealed record TableCell(HtmlNode Node, RenderStyle Style, IReadOnlyList<string> Lines, double Width, double Height, int Index);
}
