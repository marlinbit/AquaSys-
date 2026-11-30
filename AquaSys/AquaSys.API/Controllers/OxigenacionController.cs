using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Contracts.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class OxigenacionController : ControllerBase
{
    private const int UsuarioActivoPorDefecto = 2; // Encargado de Crianza
    private readonly IOxigenacionAppService _oxigenacionService;

    public OxigenacionController(IOxigenacionAppService oxigenacionService)
    {
        _oxigenacionService = oxigenacionService;
    }

    /// <summary>
    /// HU-05: Obtiene el resumen del estado de oxigenación y alertas de los estanques.
    /// </summary>
    [HttpGet("resumen")]
    [ProducesResponseType(typeof(List<EstanqueOxigenacionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerResumen()
    {
        var resumen = await _oxigenacionService.ObtenerResumenEstanquesAsync();
        return Ok(resumen);
    }

    /// <summary>
    /// HU-05: Consulta el historial de chequeos de oxigenación y sopladores con filtros opcionales.
    /// </summary>
    [HttpGet("historial")]
    [ProducesResponseType(typeof(List<ChequeoOxigenacionListadoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorial([FromQuery] FiltroHistorialOxigenacionDto filtro)
    {
        var historial = await _oxigenacionService.ObtenerHistorialAsync(filtro);
        return Ok(historial);
    }

    /// <summary>
    /// HU-05: Registra un nuevo chequeo de oxigenación y estado de sopladores (blowers).
    /// </summary>
    [HttpPost("chequeo")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarChequeo([FromBody] RegistrarChequeoOxigenacionDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct()
                .ToList();

            string mensajeConsolidado = errores.Count switch
            {
                0 => "Los datos enviados para el chequeo de oxigenación no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores en el chequeo de oxigenación: {string.Join(" | ", errores)}"
            };

            return BadRequest(new { exito = false, mensaje = mensajeConsolidado, errores });
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioActivoPorDefecto;
        }

        var resultado = await _oxigenacionService.RegistrarChequeoAsync(dto);

        if (resultado.Exito)
        {
            return StatusCode(StatusCodes.Status201Created, new { exito = true, mensaje = resultado.Mensaje });
        }

        return BadRequest(new { exito = false, mensaje = resultado.Mensaje });
    }
}
