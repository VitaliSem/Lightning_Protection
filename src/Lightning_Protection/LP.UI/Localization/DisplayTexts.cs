using LP.Core.Enums;
using LP.Core.Helpers;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.Core.Models.Settings;
using LP.UI.Resources;

namespace LP.UI.Localization;

// The LP.Core display texts in the UI language. LP.Core keeps its English texts; the values written to the drawing
// (the protector type names) stay as they are, only their display changes.
public static class DisplayTexts
{
    public static string MethodCode(CalculationMethodOption method) => Get("Method_" + method.Method + "_Code") ?? method.Code;

    public static string MethodName(CalculationMethodOption method) => Get("Method_" + method.Method + "_Name") ?? method.Name;

    public static string MethodDescription(CalculationMethodOption method) =>
        Get("Method_" + method.Method + "_Description") ?? method.Description;

    public static string AreaKind(ProtectionAreaKind kind) => Get("AreaKind_" + kind) ?? EnumHelper.GetDescription(kind);

    public static string ProtectionZone(ProtectionZoneType zone) => Get("Zone_" + zone) ?? EnumHelper.GetDescription(zone);

    /// <summary>
    /// The display name of a protector type stored in the drawing: the translation of a known type, otherwise the stored text.
    /// </summary>
    public static string ProtectorType(string? type)
    {
        var trimmed = type?.Trim() ?? "";
        var known = LightningProtectorTypeOption.All.FirstOrDefault(t => string.Equals(t.Name, trimmed, StringComparison.OrdinalIgnoreCase));

        return known is null ? trimmed : Get(ProtectorTypeKey(known)) ?? known.Name;
    }

    public static string ProtectorTypeDescription(LightningProtectorTypeOption type) =>
        Get(ProtectorTypeKey(type) + "_Description") ?? type.Description;

    public static string DrawingUnitName(DrawingUnitOption unit) => Get("Settings_Unit_" + unit.Code) ?? unit.Name;

    public static string DrawingUnitShortName(DrawingUnitOption unit) => Get("Main_StatusUnit_" + unit.Code) ?? unit.Code;

    public static string DrawingUnitDescription(DrawingUnitOption unit) =>
        Get("Settings_Unit_" + unit.Code + "_Description") ?? "1 unit = 1 " + unit.Code;

    private static string ProtectorTypeKey(LightningProtectorTypeOption type) => "ProtectorType_" + type.Name.Replace(" ", "");

    private static string? Get(string key) => Strings.ResourceManager.GetString(key, Strings.Culture);
}
