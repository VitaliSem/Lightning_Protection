using System.Globalization;
using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Calculation;
using LP.Core.Services;
using LP.Plugin.Constants;
using LP.Plugin.Models;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Commands.Prompts;

public static class ProtectionAreaPrompts
{
    public static readonly TextPromptDto Numbers = new()
    {
        Message = "\nLightning protector numbers (e.g. 1,2,5-8): ",
        FieldName = "Lightning protector numbers",
    };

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
        CalculationMethodOption.All.Select(ToMethodKeyword).ToList(),
        ToMethodKeyword(CalculationMethodOption.All[0]));

    public static KeywordPromptDto Reliability(CalculationMethodOption method) => CommonPrompts.KeywordPrompt(
        method.SelectsZone ? "\nProtection zone" : "\nProtection reliability",
        method.Reliabilities.Select(r => ToReliabilityKeyword(method, r)).ToList(),
        ToReliabilityKeyword(method, method.Reliabilities.Contains(DefaultReliability) ? DefaultReliability : method.Reliabilities[0]));

    public static CalculationMethodOption MethodFromKeyword(string? keyword) =>
        CalculationMethodOption.All.First(o => string.Equals(ToMethodKeyword(o), keyword, StringComparison.OrdinalIgnoreCase));

    public static LightningProtectionReliability ReliabilityFromKeyword(CalculationMethodOption method, string? keyword) =>
        method.Reliabilities.First(r => string.Equals(ToReliabilityKeyword(method, r), keyword, StringComparison.OrdinalIgnoreCase));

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

    public static KeywordPromptDto ConfirmRemoveCombined(IReadOnlyList<ProtectionAreaReferenceDto> areas)
    {
        var list = string.Join("; ", areas.Select(FormatArea));

        return CommonPrompts.YesNoPrompt(areas.Count == 1
                ? $"\nThese lightning protectors already have a combined protection area ({list}). Remove it?"
                : $"\nThese lightning protectors already have {areas.Count} combined protection areas ({list}). Remove them?",
            defaultValue: true);
    }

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
        string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.Built, number, hx, rx, ReliabilityHelper.ToValue(reliability),
            method.Name);

    public static string FormatBuiltInWindow(int number, double hx, LightningProtectionReliability reliability, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.BuiltInWindow, number, hx, ReliabilityHelper.ToValue(reliability),
            method.Name);

    public static string FormatBuiltSpan(ProtectionAreaSpanDto dto, (double Rx1M, double Rx2M) result, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.BuiltSpan, GetSpanSubject(dto.Kind), dto.Number1, dto.Number2,
            dto.HxM, result.Rx1M, result.Rx2M, ReliabilityHelper.ToValue(dto.Reliability), method.Name);

    public static string FormatBuiltSpanInWindow(ProtectionAreaSpanDto dto, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.BuiltSpanInWindow, GetSpanSubject(dto.Kind), dto.Number1,
            dto.Number2, dto.HxM, ReliabilityHelper.ToValue(dto.Reliability), method.Name);

    public static string FormatBuiltCombined(CombinedProtectionAreaDto dto, CombinedProtectionAreaResultDto result, CalculationMethodOption method) =>
        string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.BuiltCombined, FormatNumbers(result.PairedNumbers), dto.HxM,
            result.PairCount, result.OutlineCount, ReliabilityHelper.ToValue(dto.Reliability), method.Name);

    public static List<string> FormatCombinedOutcome(CombinedProtectionAreaDto dto, CombinedProtectionAreaResultDto result, int removedCount,
        CalculationMethodOption method)
    {
        var lines = new List<string>();

        if (!string.IsNullOrEmpty(result.Warning))
            lines.Add(result.Warning!);

        if (removedCount > 0)
            lines.Add(string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.RemovedCombined, removedCount));

        if (result.BeyondLmaxCount > 0)
            lines.Add(string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.BeyondLmax, result.BeyondLmaxCount));

        foreach (var skipped in result.SkippedPairs)
            lines.Add(string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.SkippedPair, skipped));

        if (result.UnpairedNumbers.Count > 0)
            lines.Add(string.Format(CultureInfo.InvariantCulture, PromptConstants.ProtectionAreas.Unpaired, FormatNumbers(result.UnpairedNumbers)));

        lines.Add(FormatBuiltCombined(dto, result, method));

        return lines.Select(l => l.Trim()).ToList();
    }

    public static string FormatNumbers(IEnumerable<int> numbers) => string.Join(", ", numbers.Select(n => "#" + n));

    private static string GetSpanSubject(ProtectionAreaKind kind) =>
        kind == ProtectionAreaKind.SingleWire ? PromptConstants.ProtectionAreas.WireSubject : PromptConstants.ProtectionAreas.DoubleRodSubject;

    private static string ToMethodKeyword(CalculationMethodOption method) => method.Code.Replace(' ', '-').Replace('.', '-');

    // P900, P990, P999: AutoCAD keywords cannot contain a decimal point
    private static string ToReliabilityKeyword(CalculationMethodOption method, LightningProtectionReliability reliability) => method.SelectsZone
        ? ProtectionZoneHelper.FromReliability(reliability).ToString()
        : "P" + Math.Round(ReliabilityHelper.ToValue(reliability) * 1000).ToString(CultureInfo.InvariantCulture);
}
