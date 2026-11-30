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
/// HU-08: Controlador para la clasificación de cosecha final, cuantificación de biomasa comercial apta
/// y cálculo de tasa de rechazo y merma frente a la siembra inicial (RN-07).
/// Hereda de BaseApiController para estandarizar las respuestas HTTP y el manejo semántico de errores.
/// </summary>
[Route("api/[controller]")]
public class CosechasController : BaseApiController
{
    private readonly ICosechaService _cosechaService;

    public CosechasController(ICosechaService cosechaService)
    {
        _cosechaService = cosechaService;
    }

    /// <summary>
    /// HU-08: Registra la cosecha de un lote (parcial o total), separa la biomasa apta (0.50 a 1.25 lb)
    /// frente al rechazo (< 0.50 lb), calcula la tasa de rechazo y merma, acredita biomasa para venta
    /// y libera el estanque a Mantenimiento o Disponible si se confirma el cierre definitivo de ciclo.
    /// </summary>
    /// <param name="dto">Datos de la cosecha con estanque, ejemplares/libras aptas y de rechazo, tipo de cosecha y confirmación de cierre.</param>
    /// <response code="201">Cosecha registrada con éxito, biomasa comercial acreditada para venta y estanque actualizado.</response>
    /// <response code="400">Si faltan datos obligatorios, el estanque no está en cría, el lote ya fue cerrado o los ejemplares cosechados superan la población del estanque.</response>
    /// <response code="403">Si el usuario no tiene rol autorizado (Encargado de Crianza o Administrador).</response>
    /// <response code="404">Si el estanque o lote no existe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Resultado<CosechaDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarCosecha([FromBody] RegistrarCosechaDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<CosechaDetalleDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos de la cosecha.",
                new() { "Debe proporcionar los datos de cosecha en formato JSON válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _cosechaService.RegistrarCosechaAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
    }

    /// <summary>
    /// HU-08: Consulta el historial de cosechas realizadas en la granja con filtros opcionales.
    /// </summary>
    /// <param name="estanqueId">Filtro opcional por estanque.</param>
    /// <param name="loteId">Filtro opcional por lote.</param>
    /// <param name="fechaInicio">Fecha mínima de cosecha.</param>
    /// <param name="fechaFin">Fecha máxima de cosecha.</param>
    /// <response code="200">Listado histórico de cosechas registradas.</response>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<List<CosechaDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorial(
        [FromQuery] int? estanqueId = null,
        [FromQuery] int? loteId = null,
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null)
    {
        var resultado = await _cosechaService.ObtenerHistorialAsync(estanqueId, loteId, fechaInicio, fechaFin);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-08: Consulta el detalle completo de una cosecha específica por su identificador único.
    /// </summary>
    /// <param name="id">Identificador único de la cosecha.</param>
    /// <response code="200">Detalle de la cosecha y evaluación comercial.</response>
    /// <response code="404">Si la cosecha no existe.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Resultado<CosechaDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerCosechaPorId(int id)
    {
        if (id <= 0)
        {
            return AterrizarRespuesta(Resultado<CosechaDetalleDto>.Falla(
                "El identificador de la cosecha debe ser un número entero mayor a cero.",
                new() { "ID de cosecha no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _cosechaService.ObtenerPorIdAsync(id);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-08: Consulta el resumen consolidado de rendimiento de cosechas, merma y saldos de venta para un lote específico.
    /// </summary>
    /// <param name="loteId">Identificador del lote.</param>
    /// <response code="200">Resumen integral del ciclo de cosecha del lote.</response>
    /// <response code="404">Si el lote no existe.</response>
    [HttpGet("lote/{loteId:int}")]
    [ProducesResponseType(typeof(Resultado<ResumenCosechasLoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerResumenPorLote(int loteId)
    {
        if (loteId <= 0)
        {
            return AterrizarRespuesta(Resultado<ResumenCosechasLoteDto>.Falla(
                "El identificador del lote debe ser un número entero mayor a cero.",
                new() { "ID de lote no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _cosechaService.ObtenerResumenPorLoteAsync(loteId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-08 Escenario 2 / HU-11: Consulta el saldo total de biomasa comercial apta habilitada y lista para el despacho de ventas.
    /// </summary>
    /// <param name="estanqueId">Filtro opcional por estanque origen.</param>
    /// <response code="200">Total de libras comerciales disponibles en stock de venta.</response>
    [HttpGet("biomasa-disponible")]
    [ProducesResponseType(typeof(Resultado<decimal>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerBiomasaDisponible([FromQuery] int? estanqueId = null)
    {
        var resultado = await _cosechaService.ObtenerBiomasaDisponibleParaVentaAsync(estanqueId);
        return AterrizarRespuesta(resultado);
    }
}
