using LP.Core.Services;
using LP.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LP.Data;

public class LightningProtectionDbContext(DbContextOptions<LightningProtectionDbContext> options) : DbContext(options)
{
    public DbSet<LightningProtectorEntity> LightningProtectors => Set<LightningProtectorEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LightningProtectorEntity>(entity =>
        {
            entity.ToTable("lightning_protectors");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(LightningProtectorRecordService.MaxNameLength);

            entity.Property(e => e.Type)
                .HasColumnName("type")
                .IsRequired()
                .HasMaxLength(LightningProtectorRecordService.MaxTypeLength);

            entity.Property(e => e.HeightM)
                .HasColumnName("height")
                .IsRequired();

            entity.Property(e => e.Description)
                .HasColumnName("description")
                .HasMaxLength(LightningProtectorRecordService.MaxDescriptionLength);

            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired()
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
    }
}
