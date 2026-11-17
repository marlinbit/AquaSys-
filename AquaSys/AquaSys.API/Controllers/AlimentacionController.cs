using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using AquaSys.Aplication.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AlimentacionController : ControllerBase
{
    private const int UsuarioCrianzaPorDefecto = 2; // Encargado de Crianza
    private readonly IAlimentacionService _alimentacionService;

    public AlimentacionController(IAlimentacionService alimentacionService)
    {
        _alimentacionService = alimentacionService;
    }

    /// <summary>
    /// HU-03: Registra la dosis diaria de alimento suministrada a un estanque activo,
    /// acumulando el consumo del lote y descontando automáticamente las libras del inventario en almacén (1 qq = 100 lb).
    /// </summary>
    /// <param name="dto">Datos de la ración con estanque, alimento, horario y libras o medidas dosificadas (vasito).</param>
    /// <response code="201">Ración registrada con éxito y existencias de almacén actualizadas en tiempo real.</response>
    /// <response code="400">Si las existencias en almacén son insuficientes, el estanque no está en cría o los datos son inválidos.</response>
    /// <response code="403">Si el usuario no tiene rol autorizado (Encargado de Crianza o Administrador).</response>
    [HttpPost("raciones")]
    [ProducesResponseType(typeof(Resultado<RacionDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RegistrarRacion([FromBody] RegistrarRacionDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            string mensaje = errores.Count switch
            {
                0 => "Los datos de la ración no son válidos.",
                1 => errores[0],
                _ => $"Se encontraron {errores.Count} errores en la solicitud de alimentación: {string.Join(" | ", errores)}"
            };
            return BadRequest(Resultado<RacionDetalleDto>.Falla(mensaje, errores));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _alimentacionService.RegistrarRacionAsync(dto);

        if (resultado.Exito)
        {
            return StatusCode(StatusCodes.Status201Created, resultado);
        }

        if (resultado.Mensaje.Contains("Acceso denegado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, resultado);
        }

        return BadRequest(resultado);
    }

    /// <summary>
    /// HU-03: Consulta el historial de raciones de alimentación registradas, con filtros opcionales por estanque, lote o fecha.
    /// </summary>
    [HttpGet("raciones")]
    [ProducesResponseType(typeof(Resultado<List<RacionDetalleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHistorialRaciones(
        [FromQuery] int? estanqueId,
        [FromQuery] int? loteId,
        [FromQuery] DateTime? fecha)
    {
        var resultado = await _alimentacionService.ObtenerHistorialRacionesAsync(estanqueId, loteId, fecha);
        return Ok(resultado);
    }

    /// <summary>
    /// HU-03: Consulta las raciones de alimentación de un estanque específico, opcionalmente filtradas por fecha.
    /// </summary>
    [HttpGet("raciones/estanque/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<List<RacionDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerRacionesPorEstanque(int estanqueId, [FromQuery] DateTime? fecha)
    {
        if (estanqueId <= 0)
        {
            return BadRequest(Resultado<List<RacionDetalleDto>>.Falla("El identificador del estanque debe ser un número entero mayor a cero."));
        }

        var resultado = await _alimentacionService.ObtenerRacionesPorEstanqueAsync(estanqueId, fecha);
        return Ok(resultado);
    }

    /// <summary>
    /// HU-03: Consulta todas las raciones suministradas a un lote específico a lo largo de su ciclo productivo.
    /// </summary>
    [HttpGet("raciones/lote/{loteId:int}")]
    [ProducesResponseType(typeof(Resultado<List<RacionDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerRacionesPorLote(int loteId)
    {
        if (loteId <= 0)
        {
            return BadRequest(Resultado<List<RacionDetalleDto>>.Falla("El identificador del lote debe ser un número entero mayor a cero."));
        }

        var resultado = await _alimentacionService.ObtenerRacionesPorLoteAsync(loteId);
        return Ok(resultado);
    }

    /// <summary>
    /// HU-03: Obtiene el resumen consolidado de consumo acumulado de alimento para un estanque activo (diario de hoy, mensual y total del lote).
    /// </summary>
    [HttpGet("consumo-acumulado/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<ConsumoAcumuladoEstanqueDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerConsumoAcumulado(int estanqueId)
    {
        if (estanqueId <= 0)
        {
            return BadRequest(Resultado<ConsumoAcumuladoEstanqueDto>.Falla("El identificador del estanque debe ser mayor a cero."));
        }

        var resultado = await _alimentacionService.ObtenerConsumoAcumuladoAsync(estanqueId);
        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        return NotFound(resultado);
    }

    /// <summary>
    /// HU-03 / RN-04: Consulta la pauta y dosis sugerida de alimentación para un estanque según los días de siembra de su lote activo,
    /// indicando el tipo de alimento requerido y el stock disponible en bodega.
    /// </summary>
    [HttpGet("pauta-sugerida/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<PautaSugeridaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPautaSugerida(int estanqueId)
    {
        if (estanqueId <= 0)
        {
            return BadRequest(Resultado<PautaSugeridaDto>.Falla("El identificador del estanque debe ser mayor a cero."));
        }

        var resultado = await _alimentacionService.ObtenerPautaSugeridaAsync(estanqueId);
        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        return NotFound(resultado);
    }

    /// <summary>
    /// HU-03: Modifica o corrige una ración registrada erróneamente.
    /// Ajusta automáticamente la diferencia de inventario en almacén y en el consumo del lote.
    /// </summary>
    /// <param name="id">Identificador de la ración a modificar.</param>
    /// <param name="dto">Datos actualizados de la ración (libras, horario, insumo, etc.).</param>
    [HttpPut("raciones/{id:int}")]
    [ProducesResponseType(typeof(Resultado<RacionDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarRacion(int id, [FromBody] ActualizarRacionDto dto)
    {
        if (id <= 0 || dto.Id != id)
        {
            return BadRequest(Resultado<RacionDetalleDto>.Falla("El identificador de la ruta no coincide con el identificador del cuerpo de la solicitud."));
        }

        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            return BadRequest(Resultado<RacionDetalleDto>.Falla("Datos de actualización inválidos.", errores));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _alimentacionService.ActualizarRacionAsync(dto);

        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        if (resultado.Mensaje.Contains("Acceso denegado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, resultado);
        }

        if (resultado.Mensaje.Contains("No se encontró", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(resultado);
        }

        return BadRequest(resultado);
    }

    /// <summary>
    /// HU-03: Elimina o anula una ración registrada por error.
    /// Reintegra automáticamente las libras al inventario en almacén y las resta del consumo acumulado del lote.
    /// </summary>
    /// <param name="id">Identificador de la ración a eliminar.</param>
    /// <param name="usuarioId">Identificador del usuario que autoriza la eliminación (Encargado de Crianza o Administrador).</param>
    [HttpDelete("raciones/{id:int}")]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarRacion(int id, [FromQuery] int usuarioId = UsuarioCrianzaPorDefecto)
    {
        if (id <= 0)
        {
            return BadRequest(Resultado.Falla("El identificador de la ración debe ser mayor a cero."));
        }

        var resultado = await _alimentacionService.EliminarRacionAsync(id, usuarioId);

        if (resultado.Exito)
        {
            return Ok(resultado);
        }

        if (resultado.Mensaje.Contains("Acceso denegado", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, resultado);
        }

        if (resultado.Mensaje.Contains("No se encontró", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(resultado);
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

