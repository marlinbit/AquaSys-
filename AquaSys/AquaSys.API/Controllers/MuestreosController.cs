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
/// HU-07: Controlador para el registro y monitoreo biométrico de peso promedio por estanque y lote (RN-07).
/// Hereda de BaseApiController para estandarizar las respuestas HTTP y el manejo semántico de errores.
/// </summary>
[Route("api/[controller]")]
public class MuestreosController : BaseApiController
{
    private const int UsuarioCrianzaPorDefecto = 2; // Encargado de Crianza
    private readonly IMuestreoBiometricoService _muestreoService;

    public MuestreosController(IMuestreoBiometricoService muestreoService)
    {
        _muestreoService = muestreoService;
    }

    /// <summary>
    /// HU-07: Registra un pesaje intermedio de un grupo representativo de tilapias para monitorear el engorde (RN-07).
    /// Calcula el peso promedio por pez, evalúa si está en el rango comercial óptimo (0.50 a 1.25 lb)
    /// o emite advertencia de peso insuficiente/rechazo si es menor a 0.50 lb, manteniendo la población viva intacta.
    /// </summary>
    /// <param name="dto">Datos del muestreo: estanque, cantidad de peces vivos muestreados y peso conjunto en libras.</param>
    /// <response code="201">Muestreo registrado con éxito y evaluación comercial calculada.</response>
    /// <response code="400">Si faltan datos obligatorios, el estanque no está en cría o la muestra supera la población del lote.</response>
    /// <response code="403">Si el usuario no tiene rol autorizado (Encargado de Crianza o Administrador).</response>
    /// <response code="404">Si el estanque o lote no existe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Resultado<MuestreoBiometricoDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarMuestreo([FromBody] RegistrarMuestreoBiometricoDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<MuestreoBiometricoDetalleDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos del muestreo biométrico.",
                new() { "Debe proporcionar los datos del muestreo en formato JSON válido." },
                StatusCodes.Status400BadRequest));
        }

        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            string mensaje = errores.Count switch
            {
                0 => "Los datos del muestreo biométrico no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores en la solicitud de muestreo: {string.Join(" | ", errores)}"
            };
            return AterrizarRespuesta(Resultado<MuestreoBiometricoDetalleDto>.Falla(mensaje, errores, StatusCodes.Status400BadRequest));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _muestreoService.RegistrarMuestreoAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
    }

    /// <summary>
    /// HU-07: Consulta el historial de muestreos biométricos con filtros opcionales por estanque, lote o rango de fechas.
    /// </summary>
    /// <param name="estanqueId">Filtro opcional por estanque evaluado.</param>
    /// <param name="loteId">Filtro opcional por lote evaluado.</param>
    /// <param name="fechaInicio">Filtro opcional de fecha inicial.</param>
    /// <param name="fechaFin">Filtro opcional de fecha final.</param>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<List<MuestreoBiometricoDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorial(
        [FromQuery] int? estanqueId = null,
        [FromQuery] int? loteId = null,
        [FromQuery] DateTime? fechaInicio = null,
        [FromQuery] DateTime? fechaFin = null)
    {
        var resultado = await _muestreoService.ObtenerHistorialAsync(estanqueId, loteId, fechaInicio, fechaFin);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-07: Consulta el detalle completo de un muestreo biométrico específico por su identificador.
    /// </summary>
    /// <param name="id">Identificador único del muestreo biométrico.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Resultado<MuestreoBiometricoDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var resultado = await _muestreoService.ObtenerPorIdAsync(id);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y curva de ganancia de peso del lote activo de un estanque.
    /// </summary>
    /// <param name="estanqueId">Identificador del estanque a consultar.</param>
    [HttpGet("evolucion/estanque/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<HistorialMuestreoLoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerEvolucionPorEstanque(int estanqueId)
    {
        var resultado = await _muestreoService.ObtenerEvolucionPorEstanqueAsync(estanqueId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y curva de ganancia de peso de un lote específico.
    /// </summary>
    /// <param name="loteId">Identificador único del lote.</param>
    [HttpGet("evolucion/lote/{loteId:int}")]
    [ProducesResponseType(typeof(Resultado<HistorialMuestreoLoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerEvolucionPorLote(int loteId)
    {
        var resultado = await _muestreoService.ObtenerEvolucionPorLoteAsync(loteId);
        return AterrizarRespuesta(resultado);
    }
}

