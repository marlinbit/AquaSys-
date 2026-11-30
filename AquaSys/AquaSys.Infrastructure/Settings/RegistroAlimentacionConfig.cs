using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class RegistroAlimentacionConfig : IEntityTypeConfiguration<RegistroAlimentacion>
{
    public void Configure(EntityTypeBuilder<RegistroAlimentacion> builder)
    {
        builder.ToTable("RegistrosAlimentacion");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EtapaAlimentacion)
            .HasColumnType("varchar(60)")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(r => r.Observaciones)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(r => r.NumeroMedidasVasito).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(r => r.EquivalenteVasitoLibrasAplicado).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(r => r.RacionSugeridaLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(r => r.CantidadLibrasServidas).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(r => r.CostoRacionImputado).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasOne(r => r.Lote)
            .WithMany(l => l.RegistrosAlimentacion)
            .HasForeignKey(r => r.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Estanque)
            .WithMany(e => e.RegistrosAlimentacion)
            .HasForeignKey(r => r.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.InsumoAlimento)
            .WithMany(i => i.ConsumosAlimentacion)
            .HasForeignKey(r => r.InsumoAlimentoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.PautaDosificacion)
            .WithMany()
            .HasForeignKey(r => r.PautaDosificacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.UsuarioOperario)
            .WithMany()
            .HasForeignKey(r => r.UsuarioOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.FechaAlimentacion);
        builder.HasIndex(r => r.LoteId);
    }
}
