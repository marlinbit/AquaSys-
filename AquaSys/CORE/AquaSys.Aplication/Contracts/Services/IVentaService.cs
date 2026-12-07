using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para el registro de ventas de tilapia por pesaje en libras y modalidad comercial (HU-11 / RN-08).
/// </summary>
public interface IVentaService
{
    /// <summary>
    /// HU-11: Registra una venta por pesaje en libras, aplica la tarifa por modalidad comercial (Viva o Procesada),
    /// calcula el total a cobrar, descuenta el pescado vendido del inventario cosechado y emite el comprobante interno.
    /// </summary>
    Task<Resultado<VentaDetalleDto>> RegistrarVentaAsync(RegistrarVentaDto dto);

    /// <summary>
    /// HU-11: Consulta el historial de ventas realizadas con filtros opcionales por estanque, lote, rango de fechas y modalidad.
    /// </summary>
    Task<Resultado<List<VentaDetalleDto>>> ObtenerHistorialVentasAsync(
        int? estanqueId = null,
        int? loteId = null,
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        string? modalidad = null);

    /// <summary>
    /// HU-11: Obtiene el detalle de una venta por su identificador único.
    /// </summary>
    Task<Resultado<VentaDetalleDto>> ObtenerVentaPorIdAsync(int id);

    /// <summary>
    /// HU-11: Obtiene el detalle de una venta por su folio único de comprobante (ej. 'VTA-20261124-001').
    /// </summary>
    Task<Resultado<VentaDetalleDto>> ObtenerVentaPorFolioAsync(string folio);

    /// <summary>
    /// HU-11: Cotiza rápidamente el monto total a pagar según libras y modalidad comercial, verificando bandas tarifarias autorizadas (RN-08).
    /// </summary>
    Task<Resultado<ResultadoCotizacionVentaDto>> CotizarVentaAsync(SimularCotizacionVentaDto dto);

    // =========================================================================
    // HU-12: Comprobante interno de despacho y resumen de cierre diario
    // =========================================================================

    Task<Resultado<ComprobanteVentaDto>> ObtenerComprobanteVentaAsync(int ventaId, int usuarioId);

    Task<Resultado<ComprobanteVentaDto>> ObtenerComprobantePorFolioAsync(string folio, int usuarioId);

    Task<Resultado<ComprobanteVentaDto>> ReimprimirComprobanteAsync(int ventaId, ReimprimirComprobanteDto dto);

    Task<Resultado<ResumenCierreDiarioDto>> ObtenerResumenCierreDiarioAsync(DateTime? fecha, int usuarioId);

    Task<Resultado<ResumenCierreDiarioDto>> EjecutarCierreDiarioAsync(EjecutarCierreDiarioDto dto);

    Task<Resultado<List<ResumenCierreDiarioDto>>> ObtenerHistorialCierresDiariosAsync(
        DateTime? fechaInicio = null,
        DateTime? fechaFin = null,
        int usuarioId = 1);
}
