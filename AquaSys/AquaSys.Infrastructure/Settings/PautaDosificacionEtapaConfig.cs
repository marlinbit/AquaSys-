using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class PautaDosificacionEtapaConfig : IEntityTypeConfiguration<PautaDosificacionEtapa>
{
    public void Configure(EntityTypeBuilder<PautaDosificacionEtapa> builder)
    {
        builder.ToTable("PautasDosificacion");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.CodigoPauta)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.NombreEtapa)
            .HasColumnType("varchar(100)")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.TipoAlimentoRequerido)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(p => p.IndicacionOperativa)
            .HasColumnType("varchar(300)")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(p => p.RacionMinimaLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(p => p.RacionMaximaLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(p => p.ConsumoMensualAproximadoLibras).HasColumnType("decimal(12,2)").HasPrecision(12, 2);

        builder.HasIndex(p => p.CodigoPauta).IsUnique();
    }
}
