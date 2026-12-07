using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.API.Controllers.Common;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

/// <summary>
/// HU-11: Controlador para el registro de ventas de tilapia por pesaje en libras y modalidad comercial (RN-08).
/// Soporta modalidad 'Viva' (RD$110 a RD$130/lb) y 'Procesada / Fresca' (RD$170/lb).
/// Descuenta en tiempo real el pescado vendido de la biomasa comercial cosechada (HU-08) y emite el comprobante de venta.
/// </summary>
[Route("api/[controller]")]
public class VentasController : BaseApiController
{
    private readonly IVentaService _ventaService;

    public VentasController(IVentaService ventaService)
    {
        _ventaService = ventaService;
    }

    /// <summary>
    /// HU-11: Registra una venta de tilapia por pesaje en libras según la modalidad comercial (RN-08).
    /// Calcula el importe total a cobrar, descuenta las libras del inventario comercial disponible y emite folio de comprobante.
    /// </summary>
    /// <param name="dto">Datos de la venta: estanque origen, libras pesadas, modalidad comercial y precio acordado.</param>
    /// <response code="201">Venta registrada y liquidada exitosamente con folio único de comprobante.</response>
    /// <response code="400">Si las libras son menores o iguales a cero, la tarifa está fuera de banda sin autorización o no hay suficiente biomasa cosechada.</response>
    /// <response code="403">Si el usuario no tiene permisos para despachar o la autorización de precio no proviene de un Administrador/Propietario.</response>
    /// <response code="404">Si el estanque, lote o cosecha de origen no existe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Resultado<VentaDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarVenta([FromBody] RegistrarVentaDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<VentaDetalleDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos de la venta.",
                new() { "Debe proporcionar los datos de la venta en formato JSON válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.RegistrarVentaAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
    }

    /// <summary>
    /// HU-11: Consulta el historial de ventas despachadas en la granja con filtros opcionales.
    /// </summary>
    /// <param name="estanqueId">Filtro opcional por estanque origen.</param>
    /// <param name="loteId">Filtro opcional por lote origen.</param>
    /// <param name="fechaInicio">Fecha mínima de venta.</param>
    /// <param name="fechaFin">Fecha máxima de venta.</param>
    /// <param name="modalidad">Filtro por modalidad ('Viva' o 'Procesada / Fresca').</param>
    /// <response code="200">Listado histórico de ventas realizadas.</response>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<List<VentaDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerHistorialVentas(
        [FromQuery] int? estanqueId = null,
        [FromQuery] int? loteId = null,
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null,
        [FromQuery] string? modalidad = null)
    {
        bool sinFiltros = !estanqueId.HasValue &&
                          !loteId.HasValue &&
                          !fechaInicio.HasValue &&
                          !fechaFin.HasValue &&
                          string.IsNullOrWhiteSpace(modalidad);

        if (sinFiltros)
        {
            return AterrizarRespuesta(Resultado<List<VentaDetalleDto>>.Falla(
                "Debe indicar al menos un criterio de búsqueda (estanqueId, loteId, fechaInicio, fechaFin o modalidad) para consultar las ventas.",
                new() { "No se proporcionó ningún filtro de búsqueda." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerHistorialVentasAsync(estanqueId, loteId, fechaInicio, fechaFin, modalidad);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-11: Consulta el detalle completo de una venta por su identificador único.
    /// </summary>
    /// <param name="id">Identificador único de la venta.</param>
    /// <response code="200">Detalle de la venta y datos de despacho.</response>
    /// <response code="404">Si la venta no existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Resultado<VentaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerVentaPorId(int id)
    {
        if (id <= 0)
        {
            return AterrizarRespuesta(Resultado<VentaDetalleDto>.Falla(
                "El identificador de la venta debe ser un número entero mayor a cero.",
                new() { "ID de venta no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerVentaPorIdAsync(id);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-11: Consulta una venta y su comprobante por su folio único interno (ej. 'VTA-20261124-001').
    /// </summary>
    /// <param name="folio">Folio único del comprobante emitido.</param>
    /// <response code="200">Datos de la venta asociada al comprobante.</response>
    /// <response code="404">Si no existe ninguna venta con ese folio.</response>
    [HttpGet("folio/{folio}")]
    [ProducesResponseType(typeof(Resultado<VentaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerVentaPorFolio(string folio)
    {
        if (string.IsNullOrWhiteSpace(folio))
        {
            return AterrizarRespuesta(Resultado<VentaDetalleDto>.Falla(
                "Debe proporcionar un folio de comprobante válido.",
                new() { "Folio vacío o no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerVentaPorFolioAsync(folio);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-11: Cotiza rápidamente el monto total a pagar según libras y modalidad comercial, verificando bandas tarifarias autorizadas (RN-08).
    /// </summary>
    /// <param name="dto">Parámetros de cotización: modalidad comercial, libras a cotizar y precio opcional.</param>
    /// <response code="200">Monto total estimado y verificación de banda tarifaria.</response>
    /// <response code="400">Si las libras son menores o iguales a cero o la modalidad es inválida.</response>
    [HttpPost("cotizar")]
    [ProducesResponseType(typeof(Resultado<ResultadoCotizacionVentaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CotizarVenta([FromBody] SimularCotizacionVentaDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<ResultadoCotizacionVentaDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío.",
                new() { "Debe proporcionar los datos de cotización en formato JSON válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.CotizarVentaAsync(dto);
        return AterrizarRespuesta(resultado);
    }

    // =========================================================================
    // HU-12: COMPROBANTE INTERNO DE DESPACHO Y RESUMEN DE CIERRE DIARIO
    // =========================================================================

    /// <summary>
    /// HU-12 (Escenario 1): Genera y devuelve el comprobante interno de despacho (Original) de una venta confirmada.
    /// </summary>
    [HttpGet("{id:int}/comprobante")]
    [ProducesResponseType(typeof(Resultado<ComprobanteVentaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerComprobanteVenta(int id, [FromQuery] int? usuarioId = null)
    {
        if (id <= 0)
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "El identificador de la venta debe ser un número entero mayor a cero.",
                new() { "ID de venta no válido." },
                StatusCodes.Status400BadRequest));
        }

        if (!usuarioId.HasValue || usuarioId.Value <= 0)
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "Debe indicar el identificador del usuario autorizado (usuarioId) para emitir el comprobante.",
                new() { "El parámetro usuarioId es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerComprobanteVentaAsync(id, usuarioId.Value);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-12 (Escenario 1): Genera y devuelve el comprobante interno de despacho (Original) buscando por su folio único.
    /// </summary>
    [HttpGet("comprobante/por-folio")]
    [ProducesResponseType(typeof(Resultado<ComprobanteVentaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerComprobantePorFolio(
        [FromQuery] string? folio = null,
        [FromQuery] int? usuarioId = null)
    {
        if (string.IsNullOrWhiteSpace(folio))
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "Debe proporcionar un folio de comprobante válido (ej. VTA-20261207-001).",
                new() { "El campo folio es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        if (!usuarioId.HasValue || usuarioId.Value <= 0)
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "Debe indicar el identificador del usuario autorizado (usuarioId) para consultar el comprobante.",
                new() { "El parámetro usuarioId es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerComprobantePorFolioAsync(folio, usuarioId.Value);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-12 (Escenario 2): Reimprime el comprobante de una venta confirmada incluyendo explícitamente la leyenda "Copia".
    /// </summary>
    [HttpPost("{id:int}/comprobante/reimprimir")]
    [ProducesResponseType(typeof(Resultado<ComprobanteVentaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReimprimirComprobante(int id, [FromBody] ReimprimirComprobanteDto dto)
    {
        if (id <= 0)
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "El identificador de la venta debe ser un número entero mayor a cero.",
                new() { "ID de venta no válido." },
                StatusCodes.Status400BadRequest));
        }

        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<ComprobanteVentaDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío. Debe indicar el usuario que solicita la reimpresión.",
                new() { "Datos de reimpresión no proporcionados." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ReimprimirComprobanteAsync(id, dto);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-12 (Escenario 3): Consulta el cuadre / resumen diario de ventas para una fecha específica.
    /// </summary>
    [HttpGet("cierre-diario")]
    [ProducesResponseType(typeof(Resultado<ResumenCierreDiarioDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObtenerResumenCierreDiario(
        [FromQuery] DateTime? fecha = null,
        [FromQuery] int? usuarioId = null)
    {
        if (!fecha.HasValue && (!usuarioId.HasValue || usuarioId.Value <= 0))
        {
            return AterrizarRespuesta(Resultado<ResumenCierreDiarioDto>.Falla(
                "Debe indicar la fecha de la jornada y el identificador del usuario autorizado (usuarioId) para consultar el cierre diario.",
                new() { "Los parámetros fecha y usuarioId son obligatorios." },
                StatusCodes.Status400BadRequest));
        }

        if (!fecha.HasValue)
        {
            return AterrizarRespuesta(Resultado<ResumenCierreDiarioDto>.Falla(
                "Debe indicar la fecha de la jornada (ej. 2026-12-07) para consultar el cierre diario.",
                new() { "El parámetro fecha es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        if (!usuarioId.HasValue || usuarioId.Value <= 0)
        {
            return AterrizarRespuesta(Resultado<ResumenCierreDiarioDto>.Falla(
                "Debe indicar el identificador del usuario autorizado (usuarioId) para consultar el cierre diario.",
                new() { "El parámetro usuarioId es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerResumenCierreDiarioAsync(fecha, usuarioId.Value);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-12 (Escenario 3): Ejecuta y persiste oficialmente el cierre diario de ventas en la base de datos.
    /// </summary>
    [HttpPost("cierre-diario")]
    [ProducesResponseType(typeof(Resultado<ResumenCierreDiarioDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EjecutarCierreDiario([FromBody] EjecutarCierreDiarioDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<ResumenCierreDiarioDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos del cierre diario.",
                new() { "Datos del cierre diario no proporcionados." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.EjecutarCierreDiarioAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
    }

    /// <summary>
    /// HU-12 (Escenario 3): Consulta el historial de cierres diarios oficiales generados para rendición de cuentas al Propietario.
    /// </summary>
    [HttpGet("cierres-diarios")]
    [ProducesResponseType(typeof(Resultado<List<ResumenCierreDiarioDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObtenerHistorialCierresDiarios(
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null,
        [FromQuery] int? usuarioId = null)
    {
        if (!usuarioId.HasValue || usuarioId.Value <= 0)
        {
            return AterrizarRespuesta(Resultado<List<ResumenCierreDiarioDto>>.Falla(
                "Debe indicar el identificador del usuario autorizado (usuarioId) para consultar el historial de cierres diarios.",
                new() { "El parámetro usuarioId es obligatorio." },
                StatusCodes.Status400BadRequest));
        }

        if (!fechaInicio.HasValue && !fechaFin.HasValue)
        {
            return AterrizarRespuesta(Resultado<List<ResumenCierreDiarioDto>>.Falla(
                "Debe indicar al menos una fecha de búsqueda (fechaInicio o fechaFin) para consultar el historial de cierres diarios.",
                new() { "No se especificó rango de fechas para la consulta." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _ventaService.ObtenerHistorialCierresDiariosAsync(fechaInicio, fechaFin, usuarioId.Value);
        return AterrizarRespuesta(resultado);
    }
}
