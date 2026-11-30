using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class EntradaAlmacenConfig : IEntityTypeConfiguration<EntradaAlmacen>
{
    public void Configure(EntityTypeBuilder<EntradaAlmacen> builder)
    {
        builder.ToTable("EntradasAlmacen");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.TipoEntrada)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.EtapaAlimento)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40);

        builder.Property(e => e.Proveedor)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150);

        builder.Property(e => e.NumeroFacturaReferencia)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50);

        builder.Property(e => e.CantidadQuintales).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(e => e.CantidadLibrasSumadas).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(e => e.CostoUnitario).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(e => e.CostoTotalGasto).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();

        builder.HasOne(e => e.Insumo)
            .WithMany(i => i.EntradasAlmacen)
            .HasForeignKey(e => e.InsumoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UsuarioPropietario)
            .WithMany()
            .HasForeignKey(e => e.UsuarioPropietarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.FechaEntrada);
    }
}
