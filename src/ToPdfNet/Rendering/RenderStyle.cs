using System.Globalization;
using PdfSharp.Drawing;

namespace ToPdfNet.Rendering;

internal sealed class RenderStyle
{
    public string FontFamily { get; private set; }
    public double FontSize { get; private set; }
    public bool Bold { get; private set; }
    public bool Italic { get; private set; }
    public bool Underline { get; private set; }
    public XColor Color { get; private set; } = XColors.Black;
    public XColor? BackgroundColor { get; private set; }
    public string TextAlign { get; private set; } = "left";
    public BoxSpacing Margin { get; private set; } = BoxSpacing.Zero;
    public BoxSpacing Padding { get; private set; } = BoxSpacing.Zero;
    public double BorderWidth { get; private set; }
    public XColor BorderColor { get; private set; } = XColors.Gray;
    public double? Width { get; private set; }

    public RenderStyle(string fontFamily, double fontSize)
    {
        FontFamily = fontFamily;
        FontSize = fontSize;
    }

    private RenderStyle(RenderStyle other)
    {
        FontFamily = other.FontFamily;
        FontSize = other.FontSize;
        Bold = other.Bold;
        Italic = other.Italic;
        Underline = other.Underline;
        Color = other.Color;
        BackgroundColor = other.BackgroundColor;
        TextAlign = other.TextAlign;
        Margin = other.Margin;
        Padding = other.Padding;
        BorderWidth = other.BorderWidth;
        BorderColor = other.BorderColor;
        Width = other.Width;
    }

    public RenderStyle Clone() => new(this);

    public void ApplyElementDefaults(string tagName)
    {
        switch (tagName)
        {
            case "h1":
                FontSize = 24;
                Bold = true;
                Margin = Margin with { Top = 8, Bottom = 8 };
                break;
            case "h2":
                FontSize = 20;
                Bold = true;
                Margin = Margin with { Top = 7, Bottom = 7 };
                break;
            case "h3":
                FontSize = 16;
                Bold = true;
                Margin = Margin with { Top = 6, Bottom = 6 };
                break;
            case "h4":
            case "h5":
            case "h6":
                FontSize = 13;
                Bold = true;
                Margin = Margin with { Top = 5, Bottom = 5 };
                break;
            case "p":
                Margin = Margin with { Bottom = 7 };
                break;
            case "strong":
            case "b":
                Bold = true;
                break;
            case "em":
            case "i":
                Italic = true;
                break;
            case "u":
                Underline = true;
                break;
            case "table":
                Margin = Margin with { Top = 4, Bottom = 8 };
                break;
            case "td":
            case "th":
                Bold = tagName == "th" || Bold;
                Padding = BoxSpacing.FromPoints(4);
                BorderWidth = 0.5;
                BorderColor = XColors.LightGray;
                break;
        }
    }

    public void ApplyDeclaration(string property, string value)
    {
        property = property.Trim().ToLowerInvariant();
        value = value.Trim();

        switch (property)
        {
            case "font-family":
                FontFamily = value.Split(',')[0].Trim(' ', '\'', '"');
                break;
            case "font-size":
                FontSize = CssLength.Parse(value, FontSize) ?? FontSize;
                break;
            case "font-weight":
                Bold = value.Equals("bold", StringComparison.OrdinalIgnoreCase)
                    || (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var weight) && weight >= 600);
                break;
            case "font-style":
                Italic = value.Equals("italic", StringComparison.OrdinalIgnoreCase) || value.Equals("oblique", StringComparison.OrdinalIgnoreCase);
                break;
            case "text-decoration":
                Underline = value.Contains("underline", StringComparison.OrdinalIgnoreCase);
                break;
            case "color":
                Color = ParseColor(value) ?? Color;
                break;
            case "background":
            case "background-color":
                BackgroundColor = ParseColor(value) ?? BackgroundColor;
                break;
            case "text-align":
                TextAlign = value.ToLowerInvariant();
                break;
            case "margin":
                Margin = BoxSpacing.Parse(value, FontSize) ?? Margin;
                break;
            case "margin-top":
                Margin = Margin with { Top = CssLength.Parse(value, FontSize) ?? Margin.Top };
                break;
            case "margin-right":
                Margin = Margin with { Right = CssLength.Parse(value, FontSize) ?? Margin.Right };
                break;
            case "margin-bottom":
                Margin = Margin with { Bottom = CssLength.Parse(value, FontSize) ?? Margin.Bottom };
                break;
            case "margin-left":
                Margin = Margin with { Left = CssLength.Parse(value, FontSize) ?? Margin.Left };
                break;
            case "padding":
                Padding = BoxSpacing.Parse(value, FontSize) ?? Padding;
                break;
            case "padding-top":
                Padding = Padding with { Top = CssLength.Parse(value, FontSize) ?? Padding.Top };
                break;
            case "padding-right":
                Padding = Padding with { Right = CssLength.Parse(value, FontSize) ?? Padding.Right };
                break;
            case "padding-bottom":
                Padding = Padding with { Bottom = CssLength.Parse(value, FontSize) ?? Padding.Bottom };
                break;
            case "padding-left":
                Padding = Padding with { Left = CssLength.Parse(value, FontSize) ?? Padding.Left };
                break;
            case "border":
                ApplyBorder(value);
                break;
            case "border-width":
                BorderWidth = CssLength.Parse(value, FontSize) ?? BorderWidth;
                break;
            case "border-color":
                BorderColor = ParseColor(value) ?? BorderColor;
                break;
            case "width":
                Width = CssLength.Parse(value, FontSize) ?? Width;
                break;
        }
    }

    private void ApplyBorder(string value)
    {
        foreach (var part in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (CssLength.Parse(part, FontSize) is { } width)
            {
                BorderWidth = width;
                continue;
            }

            if (ParseColor(part) is { } color)
            {
                BorderColor = color;
            }
        }

        if (BorderWidth <= 0)
        {
            BorderWidth = 0.5;
        }
    }

    private static XColor? ParseColor(string value)
    {
        value = value.Trim().ToLowerInvariant();
        if (value is "transparent" or "inherit")
        {
            return null;
        }

        if (value.StartsWith('#'))
        {
            var hex = value[1..];
            if (hex.Length == 3)
            {
                hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
            }

            if (hex.Length == 6 && int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
            {
                return XColor.FromArgb((rgb >> 16) & 0xff, (rgb >> 8) & 0xff, rgb & 0xff);
            }
        }

        return value switch
        {
            "black" => XColors.Black,
            "white" => XColors.White,
            "gray" or "grey" => XColors.Gray,
            "lightgray" or "lightgrey" => XColors.LightGray,
            "darkgray" or "darkgrey" => XColors.DarkGray,
            "red" => XColors.Red,
            "green" => XColors.Green,
            "blue" => XColors.Blue,
            "navy" => XColors.Navy,
            "maroon" => XColors.Maroon,
            "yellow" => XColors.Yellow,
            _ => null
        };
    }
}

internal readonly record struct BoxSpacing(double Top, double Right, double Bottom, double Left)
{
    public static BoxSpacing Zero { get; } = new(0, 0, 0, 0);

    public static BoxSpacing FromPoints(double value) => new(value, value, value, value);

    public static BoxSpacing? Parse(string value, double fontSize)
    {
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Length > 4)
        {
            return null;
        }

        var values = parts.Select(part => CssLength.Parse(part, fontSize)).ToArray();
        if (values.Any(item => item is null))
        {
            return null;
        }

        return values.Length switch
        {
            1 => FromPoints(values[0]!.Value),
            2 => new BoxSpacing(values[0]!.Value, values[1]!.Value, values[0]!.Value, values[1]!.Value),
            3 => new BoxSpacing(values[0]!.Value, values[1]!.Value, values[2]!.Value, values[1]!.Value),
            4 => new BoxSpacing(values[0]!.Value, values[1]!.Value, values[2]!.Value, values[3]!.Value),
            _ => null
        };
    }
}
