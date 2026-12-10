using Autodesk.AutoCAD.DatabaseServices;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaLayersDto
{
    public ObjectId AreaLayerId { get; set; }
    public ObjectId LabelLayerId { get; set; }
}
