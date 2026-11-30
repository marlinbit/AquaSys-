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
/// HU-03: Controlador para el registro diario de raciones de alimentación y descuento automático en almacén (RN-04, RN-05).
/// Hereda de BaseApiController para 'aterrizar' de forma genérica los resultados (TResult) en respuestas HTTP estandarizadas.
/// </summary>
[Route("api/[controller]")]
public class AlimentacionController : BaseApiController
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
            return AterrizarRespuesta(Resultado<RacionDetalleDto>.Falla(mensaje, errores));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _alimentacionService.RegistrarRacionAsync(dto);
        return AterrizarRespuesta(resultado, StatusCodes.Status201Created);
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
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado<List<RacionDetalleDto>>.Falla(
                "El identificador del estanque debe ser un número entero mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _alimentacionService.ObtenerRacionesPorEstanqueAsync(estanqueId, fecha);
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado<List<RacionDetalleDto>>.Falla(
                "El identificador del lote debe ser un número entero mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _alimentacionService.ObtenerRacionesPorLoteAsync(loteId);
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado<ConsumoAcumuladoEstanqueDto>.Falla(
                "El identificador del estanque debe ser mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _alimentacionService.ObtenerConsumoAcumuladoAsync(estanqueId);
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado<PautaSugeridaDto>.Falla(
                "El identificador del estanque debe ser mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _alimentacionService.ObtenerPautaSugeridaAsync(estanqueId);
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado<RacionDetalleDto>.Falla(
                "El identificador de la ruta no coincide con el identificador del cuerpo de la solicitud.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            return AterrizarRespuesta(Resultado<RacionDetalleDto>.Falla(
                "Datos de actualización inválidos.", errores, StatusCodes.Status400BadRequest));
        }

        if (dto.UsuarioId <= 0)
        {
            dto.UsuarioId = UsuarioCrianzaPorDefecto;
        }

        var resultado = await _alimentacionService.ActualizarRacionAsync(dto);
        return AterrizarRespuesta(resultado);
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
            return AterrizarRespuesta(Resultado.Falla(
                "El identificador de la ración debe ser mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _alimentacionService.EliminarRacionAsync(id, usuarioId);
        return AterrizarRespuesta(resultado);
    }
}
