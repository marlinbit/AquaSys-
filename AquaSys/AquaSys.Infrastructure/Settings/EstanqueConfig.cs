using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class EstanqueConfig : IEntityTypeConfiguration<Estanque>
{
    public void Configure(EntityTypeBuilder<Estanque> builder)
    {
        builder.ToTable("Estanques");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Codigo)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.Nombre)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.TipoMaterial)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.Estado)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(e => e.MotivoMantenimiento)
            .HasColumnType("varchar(500)")
            .HasMaxLength(500);

        builder.HasIndex(e => e.Codigo).IsUnique();
        builder.HasIndex(e => e.Estado);
    }
}
