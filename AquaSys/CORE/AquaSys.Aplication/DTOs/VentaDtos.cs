using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar una venta de tilapia por pesaje en libras y modalidad comercial (HU-11 / RN-08).
/// Soporta modalidad 'Viva' (RD$110 a RD$130/lb) y 'Procesada / Fresca' (RD$170/lb).
/// </summary>
public class RegistrarVentaDto
{
    /// <summary>Identificador del estanque de donde se extrae o pesca la tilapia (EST-01 a EST-05).</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe indicar el estanque de origen.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser un número entero mayor a cero.")]
    [JsonPropertyName("estanqueOrigenId")]
    public int EstanqueOrigenId { get; set; }

    /// <summary>Identificador opcional del lote origen. Si se omite, se deduce del estanque o de la última cosecha disponible.</summary>
    /// <example>1</example>
    [JsonPropertyName("loteOrigenId")]
    public int? LoteOrigenId { get; set; }

    /// <summary>Identificador opcional de la cosecha específica de donde se descuentan las libras.</summary>
    /// <example>1</example>
    [JsonPropertyName("cosechaOrigenId")]
    public int? CosechaOrigenId { get; set; }

    /// <summary>Nombre del cliente o comprador.</summary>
    /// <example>Restaurante Neyba Seafood SRL</example>
    [MaxLength(150, ErrorMessage = "El nombre del cliente no puede exceder 150 caracteres.")]
    [JsonPropertyName("nombreCliente")]
    public string NombreCliente { get; set; } = "Cliente de Contado";

    /// <summary>Tipo de venta: 'Al detalle' o 'Al por mayor'.</summary>
    /// <example>Al detalle</example>
    [MaxLength(30)]
    [JsonPropertyName("tipoVenta")]
    public string TipoVenta { get; set; } = "Al detalle";

    /// <summary>Modalidad comercial: 'Viva' (en pie) o 'Procesada / Fresca' (lista para el consumo) (RN-08).</summary>
    /// <example>Viva</example>
    [Required(ErrorMessage = "Debe seleccionar la modalidad comercial ('Viva' o 'Procesada / Fresca').")]
    [MaxLength(40)]
    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = "Viva";

    /// <summary>Libras pesadas en la balanza de despacho (> 0 obligatorio) (HU-11 Escenario 3).</summary>
    /// <example>50.00</example>
    [Required(ErrorMessage = "Debe indicar las libras pesadas.")]
    [Range(0.01, 100000.00, ErrorMessage = "Las libras pesadas deben ser mayores a cero.")]
    [JsonPropertyName("librasPesadas")]
    public decimal LibrasPesadas { get; set; }

    /// <summary>Precio por libra aplicado en RD$. Viva: RD$110.00 a RD$130.00; Procesada: RD$170.00 (RN-08).</summary>
    /// <example>120.00</example>
    [Required(ErrorMessage = "Debe indicar el precio por libra.")]
    [Range(0.01, 10000.00, ErrorMessage = "El precio por libra debe ser mayor a cero.")]
    [JsonPropertyName("precioPorLibra")]
    public decimal PrecioPorLibra { get; set; }

    /// <summary>Indica si el precio fuera de banda fue formalmente autorizado por el Propietario (RN-08 / Escenario 3).</summary>
    /// <example>false</example>
    [JsonPropertyName("precioFueraDeBandaAutorizado")]
    public bool PrecioFueraDeBandaAutorizado { get; set; } = false;

    /// <summary>Identificador del Propietario / Administrador que autoriza una tarifa fuera de banda.</summary>
    /// <example>1</example>
    [JsonPropertyName("usuarioAutorizadorPrecioId")]
    public int? UsuarioAutorizadorPrecioId { get; set; }

    /// <summary>Identificador del operario / Encargado de Ventas que realiza el pesaje y cobro.</summary>
    /// <example>3</example>
    [JsonPropertyName("usuarioDespachoId")]
    public int UsuarioDespachoId { get; set; } = 3;
}

/// <summary>
/// DTO con el detalle completo de la venta liquidada y el comprobante generado (HU-11).
/// </summary>
public class VentaDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("folioUnicoComprobante")]
    public string FolioUnicoComprobante { get; set; } = string.Empty;

    [JsonPropertyName("fechaHoraVenta")]
    public DateTime FechaHoraVenta { get; set; }

    [JsonPropertyName("estanqueOrigenId")]
    public int EstanqueOrigenId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("loteOrigenId")]
    public int LoteOrigenId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("cosechaOrigenId")]
    public int? CosechaOrigenId { get; set; }

    [JsonPropertyName("nombreCliente")]
    public string NombreCliente { get; set; } = string.Empty;

    [JsonPropertyName("tipoVenta")]
    public string TipoVenta { get; set; } = "Al detalle";

    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = "Viva";

    [JsonPropertyName("librasPesadas")]
    public decimal LibrasPesadas { get; set; }

    [JsonPropertyName("precioPorLibra")]
    public decimal PrecioPorLibra { get; set; }

    [JsonPropertyName("totalPagado")]
    public decimal TotalPagado { get; set; }

    [JsonPropertyName("precioFueraDeBandaAutorizado")]
    public bool PrecioFueraDeBandaAutorizado { get; set; }

    [JsonPropertyName("comprobanteEmitido")]
    public bool ComprobanteEmitido { get; set; }

    [JsonPropertyName("cantidadReimpresiones")]
    public int CantidadReimpresiones { get; set; }

    [JsonPropertyName("leyendaImpresionActual")]
    public string LeyendaImpresionActual { get; set; } = "Original";

    [JsonPropertyName("saldoBiomasaRestanteLibras")]
    public decimal SaldoBiomasaRestanteLibras { get; set; }

    [JsonPropertyName("usuarioDespachoId")]
    public int UsuarioDespachoId { get; set; }

    [JsonPropertyName("nombreUsuarioDespacho")]
    public string NombreUsuarioDespacho { get; set; } = string.Empty;

    [JsonPropertyName("mensajeCobro")]
    public string MensajeCobro { get; set; } = string.Empty;
}

/// <summary>
/// DTO para cotizar o simular rápidamente el cobro según peso y modalidad antes de confirmar el pesaje (HU-11).
/// </summary>
public class SimularCotizacionVentaDto
{
    /// <summary>Modalidad comercial: 'Viva' o 'Procesada / Fresca'.</summary>
    /// <example>Viva</example>
    [Required(ErrorMessage = "Debe especificar la modalidad comercial.")]
    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = "Viva";

    /// <summary>Libras a cotizar.</summary>
    /// <example>50.00</example>
    [Required(ErrorMessage = "Debe indicar las libras a cotizar.")]
    [Range(0.01, 100000.00, ErrorMessage = "Las libras deben ser mayores a cero.")]
    [JsonPropertyName("librasPesadas")]
    public decimal LibrasPesadas { get; set; }

    /// <summary>Precio por libra opcional. Si se omite, aplica la tarifa sugerida estándar (RD$120.00 para Viva o RD$170.00 para Procesada).</summary>
    /// <example>120.00</example>
    [JsonPropertyName("precioPorLibra")]
    public decimal? PrecioPorLibra { get; set; }
}

/// <summary>
/// DTO con el resultado de la cotización rápida de venta y evaluación de bandas tarifarias (HU-11 / RN-08).
/// </summary>
public class ResultadoCotizacionVentaDto
{
    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = string.Empty;

    [JsonPropertyName("librasPesadas")]
    public decimal LibrasPesadas { get; set; }

    [JsonPropertyName("precioPorLibraAplicado")]
    public decimal PrecioPorLibraAplicado { get; set; }

    [JsonPropertyName("totalEstimado")]
    public decimal TotalEstimado { get; set; }

    [JsonPropertyName("estaEnBandaAutorizada")]
    public bool EstaEnBandaAutorizada { get; set; }

    [JsonPropertyName("bandaMinima")]
    public decimal BandaMinima { get; set; }

    [JsonPropertyName("bandaMaxima")]
    public decimal BandaMaxima { get; set; }

    [JsonPropertyName("requiereAutorizacionPropietario")]
    public bool RequiereAutorizacionPropietario { get; set; }

    [JsonPropertyName("mensaje")]
    public string Mensaje { get; set; } = string.Empty;
}

// =========================================================================
// HU-12: GENERACIÓN E IMPRESIÓN DE COMPROBANTE DE VENTA Y CIERRE DIARIO
// =========================================================================

/// <summary>
/// HU-12 Escenarios 1 y 2: Comprobante interno de despacho emitido para una venta confirmada.
/// No constituye factura electrónica e-CF ni requiere integración con DGII.
/// </summary>
public class ComprobanteVentaDto
{
    [JsonPropertyName("nombreNegocio")]
    public string NombreNegocio { get; set; } = "Pescadería Santana (Finca Santana)";

    [JsonPropertyName("direccionNegocio")]
    public string DireccionNegocio { get; set; } = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana";

    [JsonPropertyName("telefonoNegocio")]
    public string TelefonoNegocio { get; set; } = "(829) 657-9408";

    [JsonPropertyName("tipoDocumento")]
    public string TipoDocumento { get; set; } = "Comprobante Interno de Despacho (No fiscal / Sin e-CF)";

    [JsonPropertyName("ventaId")]
    public int VentaId { get; set; }

    [JsonPropertyName("folioUnicoComprobante")]
    public string FolioUnicoComprobante { get; set; } = string.Empty;

    [JsonPropertyName("fechaHoraVenta")]
    public DateTime FechaHoraVenta { get; set; }

    [JsonPropertyName("fechaHoraEmision")]
    public DateTime FechaHoraEmision { get; set; }

    [JsonPropertyName("esCopia")]
    public bool EsCopia { get; set; }

    [JsonPropertyName("leyendaImpresion")]
    public string LeyendaImpresion { get; set; } = "Original";

    [JsonPropertyName("numeroReimpresion")]
    public int NumeroReimpresion { get; set; }

    [JsonPropertyName("cantidadReimpresionesTotales")]
    public int CantidadReimpresionesTotales { get; set; }

    [JsonPropertyName("nombreCliente")]
    public string NombreCliente { get; set; } = string.Empty;

    [JsonPropertyName("tipoVenta")]
    public string TipoVenta { get; set; } = string.Empty;

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = string.Empty;

    [JsonPropertyName("librasVendidas")]
    public decimal LibrasVendidas { get; set; }

    [JsonPropertyName("precioPorLibra")]
    public decimal PrecioPorLibra { get; set; }

    [JsonPropertyName("totalPagadoRD")]
    public decimal TotalPagadoRD { get; set; }

    [JsonPropertyName("moneda")]
    public string Moneda { get; set; } = "RD$";

    [JsonPropertyName("nombreUsuarioDespacho")]
    public string NombreUsuarioDespacho { get; set; } = string.Empty;

    [JsonPropertyName("notaPie")]
    public string NotaPie { get; set; } = "Gracias por su compra en Pescadería Santana. Comprobante interno de despacho.";
}

/// <summary>
/// HU-12 Escenario 2: DTO de entrada para solicitar la reimpresión de un comprobante con leyenda "Copia".
/// </summary>
public class ReimprimirComprobanteDto
{
    [Required(ErrorMessage = "Debe indicar el identificador del usuario que solicita la reimpresión.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del usuario debe ser mayor a cero.")]
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 3;

    [MaxLength(250, ErrorMessage = "El motivo de reimpresión no puede exceder 250 caracteres.")]
    [JsonPropertyName("motivo")]
    public string? Motivo { get; set; }
}

/// <summary>
/// HU-12 Escenario 3: DTO de entrada para ejecutar y persistir el cierre diario oficial de ventas.
/// </summary>
public class EjecutarCierreDiarioDto
{
    [JsonPropertyName("fechaJornada")]
    public DateTime? FechaJornada { get; set; }

    [MaxLength(400, ErrorMessage = "Las observaciones del cuadre no pueden exceder 400 caracteres.")]
    [JsonPropertyName("observacionesCuadre")]
    public string? ObservacionesCuadre { get; set; }

    [Required(ErrorMessage = "Debe indicar el identificador del usuario responsable del cierre diario.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del usuario responsable debe ser mayor a cero.")]
    [JsonPropertyName("usuarioResponsableId")]
    public int UsuarioResponsableId { get; set; } = 3;
}

/// <summary>
/// HU-12 Escenario 3: Línea resumida de cada venta incluida en el cuadre diario.
/// </summary>
public class VentaResumenCierreDto
{
    [JsonPropertyName("ventaId")]
    public int VentaId { get; set; }

    [JsonPropertyName("folioUnicoComprobante")]
    public string FolioUnicoComprobante { get; set; } = string.Empty;

    [JsonPropertyName("fechaHoraVenta")]
    public DateTime FechaHoraVenta { get; set; }

    [JsonPropertyName("nombreCliente")]
    public string NombreCliente { get; set; } = string.Empty;

    [JsonPropertyName("modalidadComercial")]
    public string ModalidadComercial { get; set; } = string.Empty;

    [JsonPropertyName("librasPesadas")]
    public decimal LibrasPesadas { get; set; }

    [JsonPropertyName("precioPorLibra")]
    public decimal PrecioPorLibra { get; set; }

    [JsonPropertyName("totalPagadoRD")]
    public decimal TotalPagadoRD { get; set; }

    [JsonPropertyName("cantidadReimpresiones")]
    public int CantidadReimpresiones { get; set; }
}

/// <summary>
/// HU-12 Escenario 3: Resumen consolidado de cierre diario de ventas por modalidad comercial y gran total en RD$.
/// </summary>
public class ResumenCierreDiarioDto
{
    [JsonPropertyName("cierreDiarioId")]
    public int? CierreDiarioId { get; set; }

    [JsonPropertyName("codigoCierre")]
    public string? CodigoCierre { get; set; }

    [JsonPropertyName("cierreOficialGenerado")]
    public bool CierreOficialGenerado { get; set; }

    [JsonPropertyName("fechaJornada")]
    public DateTime FechaJornada { get; set; }

    [JsonPropertyName("fechaHoraCierre")]
    public DateTime? FechaHoraCierre { get; set; }

    [JsonPropertyName("totalTransacciones")]
    public int TotalTransacciones { get; set; }

    [JsonPropertyName("cantidadVentasViva")]
    public int CantidadVentasViva { get; set; }

    [JsonPropertyName("totalLibrasModalidadViva")]
    public decimal TotalLibrasModalidadViva { get; set; }

    [JsonPropertyName("totalIngresosModalidadViva")]
    public decimal TotalIngresosModalidadViva { get; set; }

    [JsonPropertyName("cantidadVentasProcesada")]
    public int CantidadVentasProcesada { get; set; }

    [JsonPropertyName("totalLibrasModalidadProcesada")]
    public decimal TotalLibrasModalidadProcesada { get; set; }

    [JsonPropertyName("totalIngresosModalidadProcesada")]
    public decimal TotalIngresosModalidadProcesada { get; set; }

    [JsonPropertyName("granTotalLibrasVendidas")]
    public decimal GranTotalLibrasVendidas { get; set; }

    [JsonPropertyName("granTotalIngresosRD")]
    public decimal GranTotalIngresosRD { get; set; }

    [JsonPropertyName("moneda")]
    public string Moneda { get; set; } = "RD$";

    [JsonPropertyName("observacionesCuadre")]
    public string? ObservacionesCuadre { get; set; }

    [JsonPropertyName("usuarioResponsableId")]
    public int? UsuarioResponsableId { get; set; }

    [JsonPropertyName("nombreUsuarioResponsable")]
    public string? NombreUsuarioResponsable { get; set; }

    [JsonPropertyName("detalleVentas")]
    public List<VentaResumenCierreDto> DetalleVentas { get; set; } = new();
}
