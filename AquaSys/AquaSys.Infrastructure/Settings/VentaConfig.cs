using AquaSys.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AquaSys.Infrastructure.Settings;

public class VentaConfig : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.FolioUnicoComprobante)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(v => v.NombreCliente)
            .HasColumnType("varchar(150)")
            .HasMaxLength(150);

        builder.Property(v => v.TipoVenta)
            .HasColumnType("varchar(30)")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(v => v.ModalidadComercial)
            .HasColumnType("varchar(40)")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(v => v.LeyendaImpresionActual)
            .HasColumnType("varchar(20)")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(v => v.LibrasPesadas).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(v => v.PrecioPorLibra).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();
        builder.Property(v => v.TotalPagado).HasColumnType("decimal(12,2)").HasPrecision(12, 2).IsRequired();

        builder.HasOne(v => v.EstanqueOrigen)
            .WithMany(e => e.VentasOrigen)
            .HasForeignKey(v => v.EstanqueOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.LoteOrigen)
            .WithMany(l => l.Ventas)
            .HasForeignKey(v => v.LoteOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.CosechaOrigen)
            .WithMany(c => c.VentasDespachadas)
            .HasForeignKey(v => v.CosechaOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.UsuarioAutorizadorPrecio)
            .WithMany()
            .HasForeignKey(v => v.UsuarioAutorizadorPrecioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.UsuarioDespacho)
            .WithMany()
            .HasForeignKey(v => v.UsuarioDespachoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.CierreDiario)
            .WithMany(c => c.VentasIncluidas)
            .HasForeignKey(v => v.CierreDiarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => v.FolioUnicoComprobante).IsUnique();
        builder.HasIndex(v => v.FechaHoraVenta);
        builder.HasIndex(v => v.ModalidadComercial);
    }
}
