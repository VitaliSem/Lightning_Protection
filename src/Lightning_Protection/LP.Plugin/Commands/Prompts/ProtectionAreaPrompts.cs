using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Calculation;
using LP.Core.Services;
using LP.Plugin.Models;

namespace LP.Plugin.Commands.Prompts;

public static class ProtectionAreaPrompts
{
    public const string Number = "\nLightning protector number: ";

    public const string Built = "\nProtection area of lightning protector #{0} at hx = {1:0.##} m: rx = {2:0.##} m (Pз = {3:0.000}, {4}).";

    private const LightningProtectionReliability DefaultReliability = LightningProtectionReliability.P0_900;

    public static readonly NumberPromptDto Hx = new()
    {
        Message = "\nProtected height hx, m <0>: ",
        MaxValue = LightningProtectorBlockService.MaxProtectorHeight,
        FieldName = "Protected height hx",
        Unit = "m",
        DefaultValue = 0,
        AllowZero = true,
    };

    public static readonly KeywordPromptDto Method = CommonPrompts.KeywordPrompt("\nCalculation method",
        CalculationMethodOption.All.Select(o => ToMethodKeyword(o.Method)).ToList(),
        ToMethodKeyword(CalculationMethodOption.All[0].Method));

    public static KeywordPromptDto Reliability(CalculationMethodOption method) => CommonPrompts.KeywordPrompt("\nProtection reliability",
        method.Reliabilities.Select(ToReliabilityKeyword).ToList(),
        ToReliabilityKeyword(method.Reliabilities.Contains(DefaultReliability) ? DefaultReliability : method.Reliabilities[0]));

    public static CalculationMethodOption MethodFromKeyword(string? keyword) =>
        CalculationMethodOption.All.First(o => string.Equals(ToMethodKeyword(o.Method), keyword, StringComparison.OrdinalIgnoreCase));

    public static LightningProtectionReliability ReliabilityFromKeyword(CalculationMethodOption method, string? keyword) =>
        method.Reliabilities.First(r => string.Equals(ToReliabilityKeyword(r), keyword, StringComparison.OrdinalIgnoreCase));

    public static string FormatBuilt(int number, double hx, double rx, LightningProtectionReliability reliability, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, Built, number, hx, rx, ReliabilityHelper.ToValue(reliability), method.Name);

    private static string ToMethodKeyword(CalculationMethod method) => method.ToString();

    // P900, P990, P999: AutoCAD keywords cannot contain a decimal point
    private static string ToReliabilityKeyword(LightningProtectionReliability reliability) =>
        "P" + Math.Round(ReliabilityHelper.ToValue(reliability) * 1000).ToString(CultureInfo.InvariantCulture);
}
