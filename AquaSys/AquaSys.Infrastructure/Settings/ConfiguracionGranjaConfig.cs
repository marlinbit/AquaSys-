using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class ConfiguracionGranjaConfig : IEntityTypeConfiguration<ConfiguracionGranja>
{
    public void Configure(EntityTypeBuilder<ConfiguracionGranja> builder)
    {
        builder.ToTable("ConfiguracionesGranja");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.NombreComercial)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(c => c.ActividadProductiva)
            .HasColumnType("varchar(250)")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(c => c.ContactoResponsable)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(c => c.TelefonoContacto)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.DireccionFisica)
            .HasColumnType("varchar(250)")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(c => c.Latitud).HasColumnType("decimal(10,7)").HasPrecision(10, 7);
        builder.Property(c => c.Longitud).HasColumnType("decimal(10,7)").HasPrecision(10, 7);

        builder.Property(c => c.EquivalenteLibrasVasito).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.LibrasPorQuintal).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.CostoMinimoAlevin).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.CostoMaximoAlevin).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PrecioMinimoLibraViva).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PrecioMaximoLibraViva).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PrecioFijoLibraProcesada).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PesoComercialMinimoLb).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        builder.Property(c => c.PesoComercialMaximoLb).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
    }
}
