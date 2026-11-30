using Autodesk.AutoCAD.DatabaseServices;
using LP.Plugin.Acad;
using LP.Plugin.Constants;
using LP.Plugin.Models;

namespace LP.Plugin.Drawing.ProtectionAreas;

/// <summary>
/// Extended data that links a protection area entity to its protector: block handle, number, hx, reliability, method.
/// </summary>
public static class ProtectionAreaXData
{
    private const int HandleIndex = 0;
    private const int HxIndex = 2;
    private const int ReliabilityIndex = 3;
    private const int MethodIndex = 4;

    public static TypedValue[] Create(string protectorHandle, SingleRodProtectionAreaDto dto) =>
    [
        new((int)DxfCode.ExtendedDataHandle, protectorHandle),
        new((int)DxfCode.ExtendedDataInteger32, dto.Number),
        new((int)DxfCode.ExtendedDataReal, dto.HxM),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Reliability.ToString()),
        new((int)DxfCode.ExtendedDataAsciiString, dto.Method.ToString()),
    ];

    /// <summary>Reads the link of a protection area entity; returns null when the entity has none, or it is incomplete.</summary>
    public static ProtectionAreaReferenceDto? Read(Entity entity)
    {
        TypedValue[]? values = XDataHelper.GetValues(entity, AcadConstants.ProtectionAreaAppName);

        if (values is not { Length: > MethodIndex }
            || values[HandleIndex].Value is not string handle
            || values[HxIndex].Value is not double hx)
            return null;

        return new ProtectionAreaReferenceDto
        {
            Id = entity.ObjectId,
            ProtectorHandle = handle,
            HxM = hx,
            Reliability = values[ReliabilityIndex].Value as string ?? "",
            Method = values[MethodIndex].Value as string ?? "",
            IsLabel = entity is MText,
        };
    }
}
