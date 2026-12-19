using System.Globalization;

namespace YszsTools.Services;

public sealed record ExpectationInput(
    string PhysicPanel,
    string CritRate,
    string CritDmg,
    string PveDmg,
    string CopyDmg,
    bool IsChangka,
    bool IsNurseWind,
    bool IsNurse3Fire,
    string NurseMagic,
    bool IsNurseUlt,
    string NurseUltBuff,
    bool IsDefaultBuff,
    string DamageUp);

public static class ExpectationCalculator
{
    public static decimal Calculate(ExpectationInput input)
    {
        var physicPanel = Parse(input.PhysicPanel);
        var critRate = Parse(input.CritRate);
        var critDmg = Parse(input.CritDmg);
        var pveDmg = Parse(input.PveDmg);
        var copyDmg = Parse(input.CopyDmg);
        var damageUp = Parse(input.DamageUp);

        if (input.IsNurseWind)
            critRate = Math.Min(critRate + 10m, 100m);

        if (input.IsNurse3Fire)
        {
            var nurseMagic = ParseOrDefault(input.NurseMagic, 23000m);
            physicPanel += nurseMagic * 0.4m;
        }

        if (input.IsNurseUlt)
        {
            var nurseUltBuff = ParseOrDefault(input.NurseUltBuff, 100m);
            pveDmg += nurseUltBuff;
        }

        var critPart = critRate * critDmg / 10000m + 1m;
        var pvePart = (pveDmg + 100m) / 100m;
        var copyPart = (copyDmg + 100m) / 100m;
        var expectation = physicPanel * critPart * pvePart * copyPart;

        if (input.IsChangka)
            expectation *= 1.06m;

        if (input.IsDefaultBuff)
            expectation *= 1m + damageUp / 100m;

        return expectation;
    }

    public static string FormatResult(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.00", CultureInfo.InvariantCulture);

    public static bool TryParseNumber(string? text, out decimal value) =>
        decimal.TryParse(
            text,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);

    private static decimal Parse(string? text) => ParseOrDefault(text, 0m);

    private static decimal ParseOrDefault(string? text, decimal fallback) =>
        TryParseNumber(text, out var value) ? value : fallback;
}
