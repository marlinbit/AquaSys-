using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class LoteConfig : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> builder)
    {
        builder.ToTable("Lotes");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.CodigoLote)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(l => l.Especie)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(l => l.EstadoLote)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(l => l.CostoUnitarioAlevin).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(l => l.CostoTotalInicialAlevines).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(l => l.ConsumoAcumuladoAlimentoLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(l => l.CostoAcumuladoAlimento).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(l => l.CostoAcumuladoSanitario).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(l => l.BiomasaComercialDisponibleLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasOne(l => l.Estanque)
            .WithMany(e => e.Lotes)
            .HasForeignKey(l => l.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.UsuarioSiembra)
            .WithMany()
            .HasForeignKey(l => l.UsuarioSiembraId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.ReporteRentabilidad)
            .WithOne(r => r.Lote)
            .HasForeignKey<ReporteRentabilidadCiclo>(r => r.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => l.CodigoLote).IsUnique();
        builder.HasIndex(l => l.EstadoLote);
        builder.HasIndex(l => l.EstanqueId);
    }
}
