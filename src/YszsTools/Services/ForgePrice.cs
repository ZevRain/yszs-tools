using System.Globalization;
using System.Text.RegularExpressions;

namespace YszsTools.Services;

public static partial class ForgePrice
{
    public static readonly IReadOnlyList<string> Currencies = ["赫勒", "乌金"];

    public static string NormalizeCurrency(string? currency)
    {
        var value = currency?.Trim() ?? string.Empty;
        return value is "乌金" or "砂金" or "砂金/乌金" ? "乌金" : "赫勒";
    }

    public static string Format(string? amount, string? currency)
    {
        var normalizedCurrency = NormalizeCurrency(currency);
        var value = amount?.Trim() ?? string.Empty;
        if (value.Length == 0)
            return "未填写价格";

        var formatted = long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number.ToString("N0", CultureInfo.InvariantCulture)
            : value;
        return $"{formatted} {normalizedCurrency}";
    }

    public static bool TryParseLegacy(
        string? text,
        out string amount,
        out string currency,
        out string? extraNote)
    {
        amount = string.Empty;
        currency = "赫勒";
        extraNote = null;

        var value = text?.Trim() ?? string.Empty;
        if (value.Length == 0)
            return false;

        var dual = DualPricePattern().Match(value);
        if (dual.Success)
        {
            amount = dual.Groups[3].Value;
            currency = "乌金";
            extraNote = $"Wiki 原价：{value}。";
            return true;
        }

        var single = SinglePricePattern().Match(value);
        if (!single.Success)
            return false;

        amount = single.Groups[1].Value;
        currency = NormalizeCurrency(single.Groups[2].Value);
        return true;
    }

    [GeneratedRegex(@"^(\d+)\s*赫勒[、,，]\s*(\d+)\s*(砂金/乌金|砂金|乌金)$", RegexOptions.CultureInvariant)]
    private static partial Regex DualPricePattern();

    [GeneratedRegex(@"^(\d+)\s*(赫勒|砂金/乌金|砂金|乌金)$", RegexOptions.CultureInvariant)]
    private static partial Regex SinglePricePattern();
}
