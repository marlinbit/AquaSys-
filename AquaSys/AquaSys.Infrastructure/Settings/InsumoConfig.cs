using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class InsumoConfig : IEntityTypeConfiguration<Insumo>
{
    public void Configure(EntityTypeBuilder<Insumo> builder)
    {
        builder.ToTable("Insumos");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Codigo)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(i => i.NombreProducto)
            .HasColumnType("varchar(120)")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(i => i.Categoria)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(i => i.EtapaAlimento)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40);

        builder.Property(i => i.StockActualLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(i => i.StockActualQuintales).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(i => i.UmbralMinimoQuintales).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(i => i.UmbralMinimoLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(i => i.CostoReferenciaQuintal).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(i => i.CostoPromedioPorLibra).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasIndex(i => i.Codigo).IsUnique();
        builder.HasIndex(i => i.Categoria);
    }
}
