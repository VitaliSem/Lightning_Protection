using Autodesk.AutoCAD.DatabaseServices;
using LP.Core.Enums;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models.ProtectionAreas;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Extended data that links a protection area entity to its protectors: block handle, number, hx, reliability, method,
/// area kind and, for a wire area, the second protector's block handle and number.
/// </summary>
public static class ProtectionAreaXData
{
    private const int HandleIndex = 0;
    private const int HxIndex = 2;
    private const int ReliabilityIndex = 3;
    private const int MethodIndex = 4;
    private const int KindIndex = 5;
    private const int SecondHandleIndex = 6;

    public static TypedValue[] Create(string protectorHandle, SingleRodProtectionAreaDto dto) =>
    [
        new((int)DxfCode.ExtendedDataHandle, protectorHandle),
        new((int)DxfCode.ExtendedDataInteger32, dto.Number),
        new((int)DxfCode.ExtendedDataReal, dto.HxM),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Reliability.ToString()),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Method.ToString()),
        new((int)DxfCode.ExtendedDataAsciiString, ProtectionAreaKind.SingleRod.ToString()),
    ];

    public static TypedValue[] Create(string protectorHandle1, string protectorHandle2, SingleWireProtectionAreaDto dto) =>
    [
        new((int)DxfCode.ExtendedDataHandle, protectorHandle1),
        new((int)DxfCode.ExtendedDataInteger32, dto.Number1),
        new((int)DxfCode.ExtendedDataReal, dto.HxM),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Reliability.ToString()),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Method.ToString()),
        new((int)DxfCode.ExtendedDataAsciiString, ProtectionAreaKind.SingleWire.ToString()),
        new((int)DxfCode.ExtendedDataHandle, protectorHandle2),
        new((int)DxfCode.ExtendedDataInteger32, dto.Number2),
    ];

    /// <summary>
    /// Reads the link of a protection area entity of the given kind; returns null when the entity has none, it is
    /// incomplete, or the area is of another kind.
    /// </summary>
    public static ProtectionAreaReferenceDto? Read(Entity entity, ProtectionAreaKind kind)
    {
        TypedValue[]? values = XDataHelper.GetValues(entity, AcadConstants.ProtectionAreaAppName);

        if (values is not { Length: > KindIndex }
            || values[HandleIndex].Value is not string handle
            || values[HxIndex].Value is not double hx
            || values[KindIndex].Value is not string kindName
            || !Enum.TryParse(kindName, out ProtectionAreaKind storedKind)
            || storedKind != kind)
            return null;

        var secondHandle = values.Length > SecondHandleIndex ? values[SecondHandleIndex].Value as string : null;

        if (kind == ProtectionAreaKind.SingleWire && secondHandle is null)
            return null;

        return new ProtectionAreaReferenceDto
        {
            Id = entity.ObjectId,
            ProtectorHandle = handle,
            SecondProtectorHandle = secondHandle,
            Kind = kind,
            HxM = hx,
            Reliability = values[ReliabilityIndex].Value as string ?? "",
            Method = values[MethodIndex].Value as string ?? "",
            IsLabel = entity is MText,
        };
    }
}
