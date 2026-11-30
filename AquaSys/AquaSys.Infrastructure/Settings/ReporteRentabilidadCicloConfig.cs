using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class ReporteRentabilidadCicloConfig : IEntityTypeConfiguration<ReporteRentabilidadCiclo>
{
    public void Configure(EntityTypeBuilder<ReporteRentabilidadCiclo> builder)
    {
        builder.ToTable("ReportesRentabilidad");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.CostoTotalAlevines).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.CostoTotalAlimentoConsumido).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.CostoTotalInsumosSanitarios).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.CostoTotalOperativoCiclo).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.IngresosTotalesPorVentas).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.UtilidadNetaRD).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.MargenRentabilidadPorcentaje).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.TotalLibrasAlimentoConsumido).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.TotalQuintalesAlimentoConsumido).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.TotalLibrasBiomasaCosechada).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.FactorConversionAlimenticiaFCA).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();

        builder.HasOne(r => r.Estanque)
            .WithMany(e => e.ReportesRentabilidad)
            .HasForeignKey(r => r.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.UsuarioPropietario)
            .WithMany()
            .HasForeignKey(r => r.UsuarioPropietarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.LoteId).IsUnique();
    }
}
