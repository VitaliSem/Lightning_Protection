using LP.Core.Enums;

namespace LP.Plugin.Models.ProtectionAreas;

public class ProtectionAreaSpanDto : ProtectionAreaDto
{
    public int Number1 { get; set; }
    public int Number2 { get; set; }
    public ProtectionAreaKind Kind { get; set; }
}
