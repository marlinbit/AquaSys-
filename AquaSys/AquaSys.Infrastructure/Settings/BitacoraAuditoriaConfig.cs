using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class BitacoraAuditoriaConfig : IEntityTypeConfiguration<BitacoraAuditoria>
{
    public void Configure(EntityTypeBuilder<BitacoraAuditoria> builder)
    {
        builder.ToTable("BitacorasAuditoria");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.RolUsuarioEnEvento)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(b => b.Modulo)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(b => b.TipoOperacion)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(b => b.EntidadAfectada)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(b => b.DescripcionOperacion)
            .HasColumnType("varchar(1000)")
            .HasMaxLength(1000)
            .IsRequired();

        builder.HasOne(b => b.Usuario)
            .WithMany(u => u.RegistrosAuditoria)
            .HasForeignKey(b => b.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.FechaHoraEvento);
        builder.HasIndex(b => b.Modulo);
    }
}
