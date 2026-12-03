using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Calculation;
using LP.Core.Services;
using LP.Plugin.Models;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Commands.Prompts;

public static class ProtectionAreaPrompts
{
    public const string Number = "\nLightning protector number: ";

    public const string Built = "\nProtection area of lightning protector #{0} at hx = {1:0.##} m: rx = {2:0.##} m (Pз = {3:0.000}, {4}).";

    public const string Removed = "\nRemoved {0} previous protection area(s) of lightning protector #{1}.";

    public const string FirstSuspensionPoint = "\nFirst suspension point (lightning protector) number: ";

    public const string SecondSuspensionPoint = "\nSecond suspension point (lightning protector) number: ";

    public const string SameSuspensionPoints = "\nThe wire needs two different suspension points; #{0} was given twice.";

    public const string BuiltWire = "\nProtection area of the wire #{0} – #{1} at hx = {2:0.##} m: rx1 = {3:0.##} m, rx2 = {4:0.##} m (Pз = {5:0.000}, {6}).";

    public const string RemovedWire = "\nRemoved {0} previous protection area(s) of the wire #{1} – #{2}.";

    public const string FirstRod = "\nFirst rod (lightning protector) number: ";

    public const string SecondRod = "\nSecond rod (lightning protector) number: ";

    public const string SameRods = "\nThe double rod needs two different lightning protectors; #{0} was given twice.";

    public const string BuiltDoubleRod = "\nProtection area of the double rod #{0} – #{1} at hx = {2:0.##} m: rx1 = {3:0.##} m, rx2 = {4:0.##} m (Pз = {5:0.000}, {6}).";

    public const string RemovedDoubleRod = "\nRemoved {0} previous protection area(s) of the double rod #{1} – #{2}.";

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

    public static KeywordPromptDto ConfirmRemove(int number, IReadOnlyList<ProtectionAreaReferenceDto> areas)
    {
        var list = string.Join("; ", areas.Select(FormatArea));

        return CommonPrompts.YesNoPrompt(areas.Count == 1
                ? $"\nLightning protector #{number} already has a protection area ({list}). Remove it?"
                : $"\nLightning protector #{number} already has {areas.Count} protection areas ({list}). Remove them?",
            defaultValue: true);
    }

    public static KeywordPromptDto ConfirmRemoveWire(int number1, int number2, IReadOnlyList<ProtectionAreaReferenceDto> areas) =>
        ConfirmRemoveSpan($"The wire #{number1} – #{number2}", areas);

    public static KeywordPromptDto ConfirmRemoveDoubleRod(int number1, int number2, IReadOnlyList<ProtectionAreaReferenceDto> areas) =>
        ConfirmRemoveSpan($"The double rod #{number1} – #{number2}", areas);

    private static KeywordPromptDto ConfirmRemoveSpan(string subject, IReadOnlyList<ProtectionAreaReferenceDto> areas)
    {
        var list = string.Join("; ", areas.Select(FormatArea));

        return CommonPrompts.YesNoPrompt(areas.Count == 1
                ? $"\n{subject} already has a protection area ({list}). Remove it?"
                : $"\n{subject} already has {areas.Count} protection areas ({list}). Remove them?",
            defaultValue: true);
    }

    private static string FormatArea(ProtectionAreaReferenceDto area)
    {
        var reliability = Enum.TryParse(area.Reliability, out LightningProtectionReliability parsed)
            ? ReliabilityHelper.ToValue(parsed).ToString("0.000", CultureInfo.InvariantCulture)
            : area.Reliability;

        return string.Format(CultureInfo.InvariantCulture, "hx = {0:0.##} m, Pз = {1}", area.HxM, reliability);
    }

    public static string FormatBuilt(int number, double hx, double rx, LightningProtectionReliability reliability, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, Built, number, hx, rx, ReliabilityHelper.ToValue(reliability), method.Name);

    public static string FormatBuiltWire(ProtectionAreaSpanDto dto, (double Rx1M, double Rx2M) result, CalculationMethodOption method) =>
        FormatBuiltSpan(BuiltWire, dto, result, method);

    public static string FormatBuiltDoubleRod(ProtectionAreaSpanDto dto, (double Rx1M, double Rx2M) result, CalculationMethodOption method) =>
        FormatBuiltSpan(BuiltDoubleRod, dto, result, method);

    private static string FormatBuiltSpan(string format, ProtectionAreaSpanDto dto, (double Rx1M, double Rx2M) result, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, format, dto.Number1, dto.Number2, dto.HxM, result.Rx1M, result.Rx2M,
            ReliabilityHelper.ToValue(dto.Reliability), method.Name);

    private static string ToMethodKeyword(CalculationMethod method) => method.ToString();

    // P900, P990, P999: AutoCAD keywords cannot contain a decimal point
    private static string ToReliabilityKeyword(LightningProtectionReliability reliability) =>
        "P" + Math.Round(ReliabilityHelper.ToValue(reliability) * 1000).ToString(CultureInfo.InvariantCulture);
}
