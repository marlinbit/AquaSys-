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
    public async Task<IActionResult> ObtenerHistorialVentas(
        [FromQuery] int? estanqueId = null,
        [FromQuery] int? loteId = null,
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null,
        [FromQuery] string? modalidad = null)
    {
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
}
