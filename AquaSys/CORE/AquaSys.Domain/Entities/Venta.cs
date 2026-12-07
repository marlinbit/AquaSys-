using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Registro de venta de tilapia por pesaje en libras y modalidad comercial:
/// Viva (RD$110 a RD$130/lb) o Procesada / Fresca (RD$170/lb), con emisión de comprobante interno 
    public class Venta : BaseEntity
{
    /// <summary>Folio único del comprobante de venta interno de Pescadería Santana .</summary>
    [Required, MaxLength(40)]
    public string FolioUnicoComprobante { get; set; } = string.Empty;

    [Required]
    public DateTime FechaHoraVenta { get; set; }

    [Required]
    public int EstanqueOrigenId { get; set; }
    public virtual Estanque EstanqueOrigen { get; set; } = null!;

    [Required]
    public int LoteOrigenId { get; set; }
    public virtual Lote LoteOrigen { get; set; } = null!;

    public int? CosechaOrigenId { get; set; }
    public virtual Cosecha? CosechaOrigen { get; set; }

    [MaxLength(150)]
    public string NombreCliente { get; set; } = "Cliente de Contado";

    /// <summary>Tipo de venta comercial: "Al detalle" o "Al por mayor" (Sección 2).</summary>
    [Required, MaxLength(30)]
    public string TipoVenta { get; set; } = "Al detalle";

    /// <summary>Modalidad comercial: "Viva" (en pie) o "Procesada / Fresca" (lista para cocinar) .</summary>
    [Required, MaxLength(40)]
    public string ModalidadComercial { get; set; } = "Viva";

    /// <summary>Libras pesadas (> 0 obligatorio ).</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal LibrasPesadas { get; set; }

    /// <summary>Tarifa aplicada por libra: Viva (RD$110.00–RD$130.00) o Procesada (RD$170.00) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal PrecioPorLibra { get; set; }

    /// <summary>Total cobrado en RD$ calculado automáticamente (LibrasPesadas * PrecioPorLibra) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalPagado { get; set; }

    // Control de autorización de bandas de precio (HU-11, Escenario 3; RN-08)
    /// <summary>Indica si el precio aplicado estuvo fuera de las bandas estándar con permiso del Propietario.</summary>
    public bool PrecioFueraDeBandaAutorizado { get; set; } = false;

    public int? UsuarioAutorizadorPrecioId { get; set; }
    public virtual Usuario? UsuarioAutorizadorPrecio { get; set; }

    // Control de impresión y reimpresión de comprobante 
    public bool ComprobanteEmitido { get; set; } = true;
    public int CantidadReimpresiones { get; set; } = 0;
    public DateTime? FechaUltimaReimpresion { get; set; }

    /// <summary>Leyenda del comprobante: "Original" en primera emisión o "Copia" al reimprimir</summary>
    [Required, MaxLength(20)]
    public string LeyendaImpresionActual { get; set; } = "Original";

    [Required]
    public int UsuarioDespachoId { get; set; }
    public virtual Usuario UsuarioDespacho { get; set; } = null!;

    public int? CierreDiarioId { get; set; }
    public virtual CierreDiario? CierreDiario { get; set; }

    /// <summary>
    /// HU-12 Escenario 1: Verifica si la venta está confirmada y lista para emisión de comprobante interno.
    /// </summary>
    public bool EsAptaParaComprobante() =>
        ComprobanteEmitido &&
        !string.IsNullOrWhiteSpace(FolioUnicoComprobante) &&
        LibrasPesadas > 0m &&
        TotalPagado > 0m;

    /// <summary>
    /// HU-12 Escenario 2: Registra una reimpresión del comprobante marcándolo explícitamente como "Copia"
    /// sin alterar ni duplicar el monto cobrado ni las libras despachadas.
    /// </summary>
    public void RegistrarReimpresion(DateTime fechaHoraReimpresion)
    {
        if (!EsAptaParaComprobante())
        {
            throw new Exceptions.VentaInvalidaException(
                Exceptions.MensajesDominio.VentaNoConfirmadaParaComprobante(Id));
        }

        CantidadReimpresiones++;
        FechaUltimaReimpresion = fechaHoraReimpresion;
        LeyendaImpresionActual = "Copia";
        FechaUltimaModificacion = fechaHoraReimpresion;
    }
}

