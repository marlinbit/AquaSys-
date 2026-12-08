using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Contracts.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SiembrasController : ControllerBase
{
    private const int UsuarioCrianzaPorDefecto = 2; // Encargado de Crianza
    private readonly ISiembraService _siembraService;

    public SiembrasController(ISiembraService siembraService)
    {
        _siembraService = siembraService;
    }

    /// <summary>
    /// HU-02: Registra la recepción y siembra controlada de un lote de alevines de tilapia roja en un estanque disponible.
    /// </summary>
    /// <param name="dto">Datos de la siembra con cantidad (3,000 estándar), costo (RD$5.00 a RD$8.00) y verificaciones previas.</param>
    /// <response code="201">Siembra registrada exitosamente con código único de lote y estanque actualizado a 'En cría'.</response>
    /// <response code="400">Si faltan verificaciones obligatorias, el estanque no está disponible o los rangos son inválidos.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Resultado<SiembraDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarSiembra([FromBody] CrearSiembraDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            string mensaje = errores.Count switch
            {
                0 => "Los datos de la siembra no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores en la solicitud de siembra: {string.Join(" | ", errores)}"
            };
            return BadRequest(Resultado<SiembraDetalleDto>.Falla(mensaje, errores));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _siembraService.RegistrarSiembraAsync(dto);

        if (resultado.Exito)
        {
            return StatusCode(StatusCodes.Status201Created, resultado);
        }

        return BadRequest(resultado);
    }

    /// <summary>
    /// HU-02: Consulta el historial de todos los lotes de siembra registrados en la granja.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<List<SiembraDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerSiembras()
    {
        var resultado = await _siembraService.ObtenerSiembrasAsync();
        return Ok(resultado);
    }

    /// <summary>
    /// HU-02: Consulta el detalle completo de un lote de siembra por su identificador único.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Resultado<SiembraDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        if (id <= 0)
        {
            return BadRequest(Resultado<SiembraDetalleDto>.Falla("El identificador de la siembra debe ser un número entero mayor a cero."));
        }

        var resultado = await _siembraService.ObtenerSiembraPorIdAsync(id);

        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        return NotFound(resultado);
    }

    /// <summary>
    /// HU-02: Obtiene el lote de siembra activo en cría asignado a un estanque específico.
    /// </summary>
    [HttpGet("estanque/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<SiembraDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerSiembraActivaPorEstanque(int estanqueId)
    {
        if (estanqueId <= 0)
        {
            return BadRequest(Resultado<SiembraDetalleDto>.Falla("El identificador del estanque no es válido."));
        }

        var resultado = await _siembraService.ObtenerSiembraActivaPorEstanqueAsync(estanqueId);

        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        return NotFound(resultado);
    }

    /// <summary>
    /// HU-02: Actualiza datos operativos de un lote activo (población actual estimada u observaciones).
    /// El estado del ciclo solo cambia automáticamente desde Siembras y Cosechas.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(Resultado<SiembraDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarSiembra(int id, [FromBody] ActualizarSiembraDto dto)
    {
        if (id <= 0 || dto.Id != id)
        {
            return BadRequest(Resultado<SiembraDetalleDto>.Falla("El identificador de la ruta no coincide con el cuerpo de la solicitud."));
        }

        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            return BadRequest(Resultado<SiembraDetalleDto>.Falla("Datos de actualización no válidos.", errores));
        }

        var resultado = await _siembraService.ActualizarSiembraAsync(dto);

        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        return BadRequest(resultado);
    }

    private List<string> ObtenerErroresValidacion()
    {
        return ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
    }
}

