using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class CierreDiarioConfig : IEntityTypeConfiguration<CierreDiario>
{
    public void Configure(EntityTypeBuilder<CierreDiario> builder)
    {
        builder.ToTable("CierresDiarios");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CodigoCierre)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(c => c.ObservacionesCuadre)
            .HasColumnType("varchar(400)")
            .HasMaxLength(400);

        builder.Property(c => c.TotalLibrasModalidadViva).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.TotalIngresosModalidadViva).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.TotalLibrasModalidadProcesada).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.TotalIngresosModalidadProcesada).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.GranTotalLibrasVendidas).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(c => c.GranTotalIngresosRD).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();

        builder.HasOne(c => c.UsuarioResponsable)
            .WithMany()
            .HasForeignKey(c => c.UsuarioResponsableId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.CodigoCierre).IsUnique();
        builder.HasIndex(c => c.FechaJornada);
    }
}
