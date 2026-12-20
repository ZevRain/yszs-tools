using System.Globalization;
using System.Text;
using System.Windows.Media;

namespace YszsTools.Services;

public sealed record ExtensionIconVisual(string Glyph, FontFamily FontFamily);

public static class ExtensionIcon
{
    private static readonly FontFamily GlyphFont = new("Segoe MDL2 Assets");
    private static readonly FontFamily SymbolFont = new("Segoe UI Symbol");

    public static ExtensionIconVisual Resolve(string? icon)
    {
        var value = icon?.Trim() ?? string.Empty;

        if (value.Length is 4 or 5 &&
            int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var codePoint) &&
            Rune.IsValid(codePoint))
        {
            return new ExtensionIconVisual(char.ConvertFromUtf32(codePoint), GlyphFont);
        }

        if (value.Length is > 0 and <= 2)
            return new ExtensionIconVisual(value, SymbolFont);

        return new ExtensionIconVisual("\uE8FD", GlyphFont);
    }
}
