using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Extended data that links a protection area entity to its protectors, stored as key / value pairs.</summary>
public static class ProtectionAreaXData
{
    private const string HandleKey = "Handle";
    private const string NumberKey = "Number";
    private const string HxKey = "Hx";
    private const string ReliabilityKey = "Reliability";
    private const string MethodKey = "Method";
    private const string KindKey = "Kind";
    // a second (third...) protector is stored under the key followed by its position
    private const string SecondHandleKey = HandleKey + "2";
    private const string SecondNumberKey = NumberKey + "2";

    public static TypedValue[] CreateForSingleProtector(string protectorHandle, SingleRodProtectionAreaDto dto) =>
    [
        .. CreateBase(protectorHandle, dto.Number, dto),
        .. Pair(KindKey, DxfCode.ExtendedDataAsciiString, nameof(ProtectionAreaKind.SingleRod)),
    ];

    public static TypedValue[] CreateForDoubleProtectors(string protectorHandle1, string protectorHandle2, ProtectionAreaSpanDto dto) =>
    [
        .. CreateBase(protectorHandle1, dto.Number1, dto),
        .. Pair(KindKey, DxfCode.ExtendedDataAsciiString, dto.Kind.ToString()),
        .. Pair(SecondHandleKey, DxfCode.ExtendedDataHandle, protectorHandle2),
        .. Pair(SecondNumberKey, DxfCode.ExtendedDataInteger32, dto.Number2),
    ];

    public static TypedValue[] CreateForCombined(IReadOnlyList<(string Handle, int Number)> protectors, CombinedProtectionAreaDto dto) =>
    [
        .. CreateBase(protectors[0].Handle, protectors[0].Number, dto),
        .. Pair(KindKey, DxfCode.ExtendedDataAsciiString, nameof(ProtectionAreaKind.Combined)),
        .. protectors.Skip(1).SelectMany((p, i) => Pair(HandleKey + (i + 2), DxfCode.ExtendedDataHandle, p.Handle)
            .Concat(Pair(NumberKey + (i + 2), DxfCode.ExtendedDataInteger32, p.Number))),
    ];

    private static TypedValue[] CreateBase(string protectorHandle, int number, ProtectionAreaDto dto) =>
    [
        .. Pair(HandleKey, DxfCode.ExtendedDataHandle, protectorHandle),
        .. Pair(NumberKey, DxfCode.ExtendedDataInteger32, number),
        .. Pair(HxKey, DxfCode.ExtendedDataReal, dto.HxM),
        .. Pair(ReliabilityKey, DxfCode.ExtendedDataAsciiString, dto.Reliability.ToString()),
        .. Pair(MethodKey, DxfCode.ExtendedDataAsciiString, dto.Method.ToString()),
    ];

    private static TypedValue[] Pair(string key, DxfCode code, object value) =>
    [
        new((int)DxfCode.ExtendedDataAsciiString, key),
        new((int)code, value),
    ];

    /// <summary>Reads the link of a protection area entity of the given kind.</summary>
    public static ProtectionAreaReferenceDto? Read(Entity entity, ProtectionAreaKind kind)
    {
        TypedValue[]? values = XDataHelper.GetValues(entity, AcadConstants.ProtectionAreaAppName);

        if (values is null)
            return null;

        var map = ToMap(values);

        if (Get(map, HxKey) is not double hx || !IsKind(map, kind))
            return null;

        var handles = GetHandles(map);

        if (handles.Count == 0
            || kind is ProtectionAreaKind.SingleWire or ProtectionAreaKind.DoubleRod && handles.Count < 2)
            return null;

        return new ProtectionAreaReferenceDto
        {
            Id = entity.ObjectId,
            ProtectorHandles = handles,
            Kind = kind,
            HxM = hx,
            Reliability = Get(map, ReliabilityKey) as string ?? "",
            Method = Get(map, MethodKey) as string ?? "",
            IsLabel = entity is MText,
        };
    }

    private static List<string> GetHandles(Dictionary<string, object> map)
    {
        var handles = new List<string>();

        for (var i = 1; Get(map, i == 1 ? HandleKey : HandleKey + i) is string handle; i++)
            handles.Add(handle);

        return handles;
    }

    private static Dictionary<string, object> ToMap(TypedValue[] values)
    {
        var map = new Dictionary<string, object>();

        for (var i = 0; i + 1 < values.Length; i += 2)
        {
            if (values[i].Value is string key)
                map[key] = values[i + 1].Value;
        }

        return map;
    }

    private static bool IsKind(Dictionary<string, object> map, ProtectionAreaKind kind) =>
        Get(map, KindKey) is string kindName
        && Enum.TryParse(kindName, out ProtectionAreaKind storedKind)
        && storedKind == kind;

    private static object? Get(Dictionary<string, object> map, string key) =>
        map.TryGetValue(key, out var value) ? value : null;
}
