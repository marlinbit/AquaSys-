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
/// HU-06: Controlador para el registro y seguimiento de aplicaciones sanitarias y desparasitantes en el agua (RN-06).
/// Hereda de BaseApiController para 'aterrizar' de forma genérica los resultados (TResult) en respuestas HTTP estandarizadas.
/// </summary>
[Route("api/[controller]")]
public class SanidadController : BaseApiController
{
    private const int UsuarioCrianzaPorDefecto = 2; // Encargado de Crianza
    private readonly ISanidadService _sanidadService;

    public SanidadController(ISanidadService sanidadService)
    {
        _sanidadService = sanidadService;
    }

    /// <summary>
    /// HU-06: Registra un tratamiento sanitario o desparasitante disuelto directamente en el agua del estanque (RN-06).
    /// Descuenta la dosis del almacén en tiempo real (RN-05) e imputa el costo al lote activo.
    /// </summary>
    /// <param name="dto">Datos del tratamiento: estanque, insumo sanitario, tipo de anomalía y síntoma observado.</param>
    /// <response code="201">Tratamiento registrado con éxito y descuento aplicado al inventario de almacén.</response>
    /// <response code="400">Si faltan datos obligatorios (estanque, síntoma) o si el stock en almacén es insuficiente.</response>
    /// <response code="403">Si el usuario no tiene rol autorizado (Encargado de Crianza o Administrador).</response>
    /// <response code="404">Si el estanque o insumo no existe, o si el estanque no tiene un lote activo en cría.</response>
    [HttpPost("aplicaciones")]
    [ProducesResponseType(typeof(Resultado<AplicacionSanitariaDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarAplicacion([FromBody] RegistrarAplicacionSanitariaDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            string mensaje = errores.Count switch
            {
                0 => "Los datos de la aplicación sanitaria no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores en la solicitud sanitaria: {string.Join(" | ", errores)}"
            };
            return AterrizarRespuesta(Resultado<AplicacionSanitariaDetalleDto>.Falla(mensaje, errores, StatusCodes.Status400BadRequest));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _sanidadService.RegistrarAplicacionAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
    }

    /// <summary>
    /// HU-06: Consulta el historial de aplicaciones sanitarias registradas con filtros opcionales.
    /// </summary>
    [HttpGet("historial")]
    [ProducesResponseType(typeof(Resultado<List<AplicacionSanitariaDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorial(
        [FromQuery] int? estanqueId,
        [FromQuery] int? loteId,
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin)
    {
        var resultado = await _sanidadService.ObtenerHistorialAsync(estanqueId, loteId, fechaInicio, fechaFin);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-06 Escenario 3: Consulta cronológica de los tratamientos sanitarios recibidos por un lote a lo largo de su ciclo.
    /// Esencial para la trazabilidad biológica en la ficha del lote antes de autorizar la cosecha.
    /// </summary>
    /// <param name="loteId">Identificador del lote.</param>
    [HttpGet("lote/{loteId:int}")]
    [ProducesResponseType(typeof(Resultado<ResumenSanitarioLoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerHistorialPorLote(int loteId)
    {
        if (loteId <= 0)
        {
            return AterrizarRespuesta(Resultado<ResumenSanitarioLoteDto>.Falla(
                "El identificador del lote debe ser un número entero mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _sanidadService.ObtenerHistorialPorLoteAsync(loteId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-06: Consulta los desparasitantes e insumos sanitarios disponibles en el almacén con su existencia actual en libras.
    /// </summary>
    [HttpGet("insumos-disponibles")]
    [ProducesResponseType(typeof(Resultado<List<InsumoSanitarioDisponibleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerInsumosDisponibles()
    {
        var resultado = await _sanidadService.ObtenerInsumosSanitariosDisponiblesAsync();
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-06: Anula una aplicación sanitaria registrada por error, reintegrando las libras al almacén y revirtiendo el costo en el lote.
    /// </summary>
    /// <param name="id">Identificador de la aplicación sanitaria a anular.</param>
    /// <param name="motivo">Motivo de la anulación técnica.</param>
    /// <param name="usuarioId">Identificador del usuario que autoriza.</param>
    [HttpDelete("aplicaciones/{id:int}")]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AnularAplicacion(
        int id, 
        [FromQuery] string motivo = "Anulación por error en digitación", 
        [FromQuery] int usuarioId = UsuarioCrianzaPorDefecto)
    {
        if (id <= 0)
        {
            return AterrizarRespuesta(Resultado.Falla(
                "El identificador de la aplicación debe ser mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _sanidadService.AnularAplicacionAsync(id, usuarioId, motivo);
        return AterrizarRespuesta(resultado);
    }
}
