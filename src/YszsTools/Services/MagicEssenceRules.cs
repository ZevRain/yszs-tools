using System.Globalization;

namespace YszsTools.Services;

public static class MagicEssenceRules
{
    public static IReadOnlyList<string> Tiers { get; } =
    [
        "最下级",
        "下级",
        "普通级",
        "上级",
        "最上级",
    ];

    public static long GetLowestEquivalent(string? tier, int quantity)
    {
        if (quantity <= 0)
            return 0;

        var factor = tier switch
        {
            "最下级" => 1L,
            "下级" => 50L,
            "普通级" => 2_500L,
            "上级" => 125_000L,
            "最上级" => 6_250_000L,
            _ => 0L,
        };

        if (factor == 0)
            return 0;

        try
        {
            return checked(factor * quantity);
        }
        catch (OverflowException)
        {
            return 0;
        }
    }

    public static long GetDeconstructionHeller(long materialGold) => materialGold / 2;

    public static string FormatMaterialGoldBreakdown(long materialGold)
    {
        if (materialGold <= 0)
            return "无";

        var remaining = materialGold;
        var parts = new List<string>();
        var tiers = new (string Name, long Factor)[]
        {
            ("最上级", 6_250_000L),
            ("上级", 125_000L),
            ("普通级", 2_500L),
            ("下级", 50L),
            ("最下级", 1L),
        };

        foreach (var (name, factor) in tiers)
        {
            var count = remaining / factor;
            if (count <= 0)
                continue;

            parts.Add($"{name} ×{count.ToString("N0", CultureInfo.InvariantCulture)}");
            remaining %= factor;
        }

        return parts.Count == 0 ? "无" : string.Join("、", parts);
    }
}
