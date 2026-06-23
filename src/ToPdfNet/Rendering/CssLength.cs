using System.Globalization;

namespace ToPdfNet.Rendering;

internal static class CssLength
{
    public static double? Parse(string? value, double relativeToFontSize)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value = value.Trim().ToLowerInvariant();
        if (value == "0")
        {
            return 0;
        }

        var unitIndex = value.Length;
        while (unitIndex > 0 && (char.IsLetter(value[unitIndex - 1]) || value[unitIndex - 1] == '%'))
        {
            unitIndex--;
        }

        var numberText = value[..unitIndex].Trim();
        if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        var unit = value[unitIndex..];
        return unit switch
        {
            "" or "pt" => number,
            "px" => number * 0.75,
            "in" => number * 72,
            "cm" => number * 72 / 2.54,
            "mm" => number * 72 / 25.4,
            "em" => number * relativeToFontSize,
            "rem" => number * relativeToFontSize,
            _ => null
        };
    }
}
