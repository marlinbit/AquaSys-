using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class MuestreoBiometricoConfig : IEntityTypeConfiguration<MuestreoBiometrico>
{
    public void Configure(EntityTypeBuilder<MuestreoBiometrico> builder)
    {
        builder.ToTable("MuestreosBiometricos");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Observaciones)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(m => m.PesoConjuntoMuestraLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(m => m.PesoPromedioUnitarioLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(m => m.GananciaPesoRespectoAnteriorLb).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasOne(m => m.Estanque)
            .WithMany(e => e.MuestreosBiometricos)
            .HasForeignKey(m => m.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Lote)
            .WithMany(l => l.MuestreosBiometricos)
            .HasForeignKey(m => m.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.UsuarioOperario)
            .WithMany()
            .HasForeignKey(m => m.UsuarioOperarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => m.FechaMuestreo);
        builder.HasIndex(m => m.LoteId);
    }
}
