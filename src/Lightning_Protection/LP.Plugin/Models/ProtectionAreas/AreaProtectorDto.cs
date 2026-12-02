using LP.Core.Models.LightningProtectors.Block;
using LP.Plugin.Models.Blocks;

namespace LP.Plugin.Models.ProtectionAreas;

public class AreaProtectorDto
{
    public LightningProtectorReferenceDto Reference { get; set; } = new();
    public LightningProtectorBlockData Data { get; set; } = null!;
}
