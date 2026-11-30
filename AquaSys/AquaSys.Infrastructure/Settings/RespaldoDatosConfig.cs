using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class RespaldoDatosConfig : IEntityTypeConfiguration<RespaldoDatos>
{
    public void Configure(EntityTypeBuilder<RespaldoDatos> builder)
    {
        builder.ToTable("RespaldosDatos");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TipoRespaldo)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(r => r.RutaDestinoArchivo)
            .HasColumnType("varchar(500)")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(r => r.NombreArchivoComprimido)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(r => r.HashIntegridad)
            .HasColumnType("varchar(128)")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(r => r.Estado)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(r => r.Observaciones)
            .HasColumnType("varchar(400)")
            .HasMaxLength(400);

        builder.HasOne(r => r.UsuarioAdministrador)
            .WithMany(u => u.RespaldosEjecutados)
            .HasForeignKey(r => r.UsuarioAdministradorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.FechaHoraRespaldo);
    }
}
