using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class RegistroOxigenacionConfig : IEntityTypeConfiguration<RegistroOxigenacion>
{
    public void Configure(EntityTypeBuilder<RegistroOxigenacion> builder)
    {
        builder.ToTable("RegistrosOxigenacion");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EstadoOperativo)
            .HasColumnType("varchar(50)")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(r => r.EquipoSupervisado)
            .HasColumnType("varchar(80)")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(r => r.ObservacionIncidencia)
            .HasColumnType("varchar(500)")
            .HasMaxLength(500);

        builder.HasOne(r => r.Estanque)
            .WithMany(e => e.RegistrosOxigenacion)
            .HasForeignKey(r => r.EstanqueId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Lote)
            .WithMany()
            .HasForeignKey(r => r.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.UsuarioResponsable)
            .WithMany()
            .HasForeignKey(r => r.UsuarioResponsableId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.FechaHoraChequeo);
        builder.HasIndex(r => r.EstanqueId);
    }
}
