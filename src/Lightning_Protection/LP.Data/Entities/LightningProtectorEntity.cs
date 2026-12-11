namespace LP.Data.Entities;

public class LightningProtectorEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public double HeightM { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
