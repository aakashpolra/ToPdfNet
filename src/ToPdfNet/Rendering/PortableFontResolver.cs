using PdfSharp.Fonts;
using PdfSharp.WPFonts;

namespace ToPdfNet.Rendering;

internal sealed class PortableFontResolver : IFontResolver
{
    private const string Regular = "SegoeWP";
    private const string Bold = "SegoeWPBold";
    private const string Italic = "SegoeWP";

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        if (isBold)
        {
            return new FontResolverInfo(Bold, false, isItalic);
        }

        if (isItalic)
        {
            return new FontResolverInfo(Italic, false, true);
        }

        return new FontResolverInfo(Regular);
    }

    public byte[] GetFont(string faceName) => faceName switch
    {
        Regular => FontDataHelper.SegoeWP,
        Bold => FontDataHelper.SegoeWPBold,
        _ => FontDataHelper.SegoeWP
    };
}
