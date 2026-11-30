using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class CosechaConfig : IEntityTypeConfiguration<Cosecha>
{
    public void Configure(EntityTypeBuilder<Cosecha> builder)
    {
        builder.ToTable("Cosechas");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TipoCosecha)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.NuevoEstadoEstanque)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30);

        builder.Property(c => c.Observaciones)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300);

        builder.Property(c => c.LibrasBiomasaComercialApta).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.LibrasBiomasaRechazo).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.TotalLibrasCosechadas).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PorcentajeBiomasaComercial).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.TasaRechazoPorcentaje).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PorcentajeMerma).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.LibrasHabilitadasParaVenta).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.LibrasDisponiblesActuales).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasOne(c => c.Estanque)
            .WithMany(e => e.Cosechas)
            .HasForeignKey(c => c.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Lote)
            .WithMany(l => l.Cosechas)
            .HasForeignKey(c => c.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.UsuarioResponsable)
            .WithMany()
            .HasForeignKey(c => c.UsuarioResponsableId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.FechaCosecha);
        builder.HasIndex(c => c.LoteId);
    }
}
