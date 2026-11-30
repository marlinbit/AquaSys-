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
/// HU-04: Controlador para la consulta de la guía de dosificación sugerida según la edad y etapa del lote (RN-04).
/// Hereda de BaseApiController para 'aterrizar' genéricamente los objetos Resultado&lt;T&gt; (TResult) en respuestas HTTP.
/// </summary>
[Route("api/[controller]")]
public class DosificacionController : BaseApiController
{
    private readonly IDosificacionService _dosificacionService;

    public DosificacionController(IDosificacionService dosificacionService)
    {
        _dosificacionService = dosificacionService;
    }

    /// <summary>
    /// HU-04: Consulta la guía de dosificación sugerida para el lote activo de un estanque.
    /// Valida los tres escenarios:
    /// - Escenario 1: Días 1 a 21 (Semana 1: 0.75 lb, Semana 2: 1.50 lb, vasito dosificador).
    /// - Escenario 2: Día 22 (Notificación de cambio a 5.00 lb de alimento Crecimiento hasta los 2 meses).
    /// - Escenario 3: Día 60+ (Régimen intensivo de 20 a 25 lb de Engorde cada 2 horas).
    /// </summary>
    /// <param name="estanqueId">Identificador del estanque (1 a 5).</param>
    /// <response code="200">Guía de dosificación calculada exitosamente con el estado actual del inventario.</response>
    /// <response code="404">Si el estanque no existe o no tiene un lote activo en ciclo de cría.</response>
    [HttpGet("guia/{estanqueId:int}")]
    [ProducesResponseType(typeof(Resultado<GuiaDosificacionEstanqueDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerGuiaPorEstanque(int estanqueId)
    {
        if (estanqueId <= 0)
        {
            return AterrizarRespuesta(Resultado<GuiaDosificacionEstanqueDto>.Falla(
                "El identificador del estanque debe ser mayor a cero.",
                codigoEstado: StatusCodes.Status400BadRequest));
        }

        var resultado = await _dosificacionService.ObtenerGuiaDosificacionEstanqueAsync(estanqueId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-04: Consulta el catálogo oficial de pautas de dosificación escalonadas parametrizadas en la granja.
    /// </summary>
    [HttpGet("catalogo-pautas")]
    [ProducesResponseType(typeof(Resultado<List<PautaDosificacionCatalogoDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCatalogoPautas()
    {
        var resultado = await _dosificacionService.ObtenerCatalogoPautasAsync();
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-04: Obtiene el resumen consolidado de dosificación diaria para todos los estanques de la granja.
    /// Permite al Encargado de Crianza revisar en una sola llamada qué etapa y dosis corresponde a cada estanque hoy.
    /// </summary>
    [HttpGet("estanques-resumen")]
    [ProducesResponseType(typeof(Resultado<List<GuiaDosificacionEstanqueDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerResumenTodosEstanques()
    {
        var resultado = await _dosificacionService.ObtenerResumenDosificacionTodosEstanquesAsync();
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-04: Simula o proyecta la pauta de alimentación según días de edad o fecha de siembra.
    /// Útil para planificar compras y verificar transiciones de dieta antes de que ocurran.
    /// </summary>
    /// <param name="dto">Datos para la simulación (días de edad o fecha de siembra).</param>
    [HttpPost("simular")]
    [ProducesResponseType(typeof(Resultado<SimulacionDosificacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SimularPauta([FromBody] SimularPautaDosificacionDto dto)
    {
        if (!ModelState.IsValid)
        {
            var errores = ObtenerErroresValidacion();
            return AterrizarRespuesta(Resultado<SimulacionDosificacionDto>.Falla(
                "Datos de simulación inválidos.", errores, StatusCodes.Status400BadRequest));
        }

        var resultado = await _dosificacionService.SimularPautaDosificacionAsync(dto);
        return AterrizarRespuesta(resultado);
    }
}
