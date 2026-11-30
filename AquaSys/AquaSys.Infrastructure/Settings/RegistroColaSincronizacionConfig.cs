using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class RegistroColaSincronizacionConfig : IEntityTypeConfiguration<RegistroColaSincronizacion>
{
    public void Configure(EntityTypeBuilder<RegistroColaSincronizacion> builder)
    {
        builder.ToTable("ColaSincronizacion");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Modulo)
            .HasColumnType("varchar(60)")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(c => c.TipoOperacion)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.PayloadJson)
            .IsRequired();

        builder.Property(c => c.DestinoSincronizacion)
            .HasColumnType("varchar(200)")
            .HasMaxLength(200);

        builder.HasIndex(c => c.TransaccionGuid).IsUnique();
        builder.HasIndex(c => c.Sincronizado);
    }
}
