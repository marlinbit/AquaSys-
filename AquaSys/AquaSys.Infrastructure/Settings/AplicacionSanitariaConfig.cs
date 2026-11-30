using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class AplicacionSanitariaConfig : IEntityTypeConfiguration<AplicacionSanitaria>
{
    public void Configure(EntityTypeBuilder<AplicacionSanitaria> builder)
    {
        builder.ToTable("AplicacionesSanitarias");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TipoAnomaliaDetectada)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(a => a.SintomaObservado)
            .HasColumnType("varchar(500)")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.UnidadMedida)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.MetodoAplicacion)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(a => a.Observaciones)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(a => a.DosisAplicada).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(a => a.CostoTratamientoImputado).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasOne(a => a.Estanque)
            .WithMany(e => e.AplicacionesSanitarias)
            .HasForeignKey(a => a.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Lote)
            .WithMany(l => l.AplicacionesSanitarias)
            .HasForeignKey(a => a.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.InsumoSanitario)
            .WithMany(i => i.ConsumosSanitarios)
            .HasForeignKey(a => a.InsumoSanitarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.UsuarioOperario)
            .WithMany()
            .HasForeignKey(a => a.UsuarioOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.FechaHoraAplicacion);
        builder.HasIndex(a => a.LoteId);
    }
}
