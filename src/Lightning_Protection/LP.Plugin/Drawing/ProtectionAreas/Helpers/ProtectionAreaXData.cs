using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas.Helpers;

/// <summary>Extended data that links a protection area entity to its protectors, stored as key / value pairs.</summary>
public static class ProtectionAreaXData
{
    private const string AreaIdKey = "Area";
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
        .. Pair(AreaIdKey, DxfCode.ExtendedDataAsciiString, Guid.NewGuid().ToString("N")),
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

    /// <summary>Reads the link of a protection area entity of the given kind, or of any kind when it is not specified.</summary>
    public static ProtectionAreaReferenceDto? Read(Entity entity, ProtectionAreaKind kind = ProtectionAreaKind.NotSpecified)
    {
        TypedValue[]? values = XDataHelper.GetValues(entity, AcadConstants.ProtectionAreaAppName);

        if (values is null)
            return null;

        var map = ToMap(values);

        if (Get(map, HxKey) is not double hx
            || !TryGetEnum(map, KindKey, out ProtectionAreaKind storedKind)
            || kind != ProtectionAreaKind.NotSpecified && storedKind != kind)
            return null;

        var handles = GetHandles(map);

        if (handles.Count == 0
            || storedKind is ProtectionAreaKind.SingleWire or ProtectionAreaKind.DoubleRod && handles.Count < 2)
            return null;

        return new ProtectionAreaReferenceDto
        {
            Id = entity.ObjectId,
            AreaId = Get(map, AreaIdKey) as string ?? "",
            ProtectorHandles = handles,
            Kind = storedKind,
            HxM = hx,
            Reliability = Get(map, ReliabilityKey) as string ?? "",
            Method = Get(map, MethodKey) as string ?? "",
            IsLabel = entity is MText,
        };
    }

    /// <summary>
    /// Reads the link of a protection area entity of any kind together with the build it belongs to;
    /// entities without a build identifier are skipped.
    /// </summary>
    public static ProtectionAreaEntryDto? ReadEntry(Entity entity)
    {
        TypedValue[]? values = XDataHelper.GetValues(entity, AcadConstants.ProtectionAreaAppName);

        if (values is null)
            return null;

        var map = ToMap(values);

        if (Get(map, AreaIdKey) is not string areaId || areaId.Length == 0
            || Get(map, HxKey) is not double hx
            || !TryGetEnum(map, KindKey, out ProtectionAreaKind kind)
            || !TryGetEnum(map, ReliabilityKey, out LightningProtectionReliability reliability)
            || !TryGetEnum(map, MethodKey, out CalculationMethod method))
            return null;

        var protectors = GetProtectors(map);

        if (protectors.Count == 0)
            return null;

        return new ProtectionAreaEntryDto
        {
            Id = entity.ObjectId,
            Handle = entity.Handle.ToString(),
            AreaId = areaId,
            Kind = kind,
            Protectors = protectors,
            HxM = hx,
            Reliability = reliability,
            Method = method,
            IsLabel = entity is MText,
        };
    }

    private static List<(string Handle, int Number)> GetProtectors(Dictionary<string, object> map)
    {
        var protectors = new List<(string Handle, int Number)>();

        for (var i = 1;
             Get(map, i == 1 ? HandleKey : HandleKey + i) is string handle && Get(map, i == 1 ? NumberKey : NumberKey + i) is int number;
             i++)
            protectors.Add((handle, number));

        return protectors;
    }

    private static bool TryGetEnum<T>(Dictionary<string, object> map, string key, out T value) where T : struct, Enum
    {
        value = default;

        return Get(map, key) is string name
               && Enum.TryParse(name, out value)
               && Enum.IsDefined(typeof(T), value)
               && !value.Equals(default(T));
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

    private static object? Get(Dictionary<string, object> map, string key) =>
        map.TryGetValue(key, out var value) ? value : null;
}
