using LP.Core.Models.LightningProtectors.Block;

namespace LP.Plugin.Models.Blocks;

public class LightningProtectorDto
{
    public LightningProtectorReferenceDto Reference { get; set; } = new();
    public LightningProtectorBlockData Data { get; set; } = null!;
}
