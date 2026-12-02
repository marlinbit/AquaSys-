using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.API.Controllers.Common;
using AquaSys.Aplication.Contracts.Services;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AquaSys.API.Controllers;

/// <summary>
/// HU-10: Controlador para el monitoreo en tiempo real de existencias en almacén (quintales y libras),
/// alertas preventivas de stock mínimo y configuración de umbrales (RN-05).
/// </summary>
[Route("api/almacen/monitoreo")]
public class MonitoreoAlmacenController : BaseApiController
{
    private readonly IMonitoreoAlmacenService _monitoreoService;

    public MonitoreoAlmacenController(IMonitoreoAlmacenService monitoreoService)
    {
        _monitoreoService = monitoreoService;
    }

    /// <summary>
    /// HU-10 Escenario 1 y 2: Obtiene el panel consolidado de monitoreo de existencias en quintales y libras con semáforo de alertas.
    /// </summary>
    /// <param name="categoria">Filtro opcional por categoría ('Alimento Balanceado' o 'Insumo Sanitario').</param>
    /// <param name="soloConAlerta">Si es true, devuelve únicamente insumos con alerta activa (Agotado, Stock Crítico o Preventiva).</param>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<PanelMonitoreoAlmacenDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPanelMonitoreo(
        [FromQuery] string? categoria = null,
        [FromQuery] bool soloConAlerta = false)
    {
        var resultado = await _monitoreoService.ObtenerPanelMonitoreoAsync(categoria, soloConAlerta);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-10 Escenario 2: Obtiene el listado prioritario de insumos con alertas preventivas o críticas de stock mínimo.
    /// </summary>
    [HttpGet("alertas")]
    [ProducesResponseType(typeof(Resultado<List<EstadoExistenciaInsumoDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerAlertasStock()
    {
        var resultado = await _monitoreoService.ObtenerAlertasStockCriticoAsync();
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-10: Consulta el detalle de existencia y estado de alerta de un insumo específico por su ID.
    /// </summary>
    /// <param name="insumoId">Identificador del insumo.</param>
    [HttpGet("insumo/{insumoId:int}")]
    [ProducesResponseType(typeof(Resultado<EstadoExistenciaInsumoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerDetalleInsumo(int insumoId)
    {
        if (insumoId <= 0)
        {
            return AterrizarRespuesta(Resultado<EstadoExistenciaInsumoDto>.Falla(
                "El identificador del insumo debe ser un número entero mayor a cero.",
                new() { "ID de insumo no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _monitoreoService.ObtenerDetalleExistenciaInsumoAsync(insumoId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-10 Escenario 3: Reconfigura el umbral mínimo preventivo en quintales/libras de un insumo (Exclusivo Propietario / Administrador).
    /// </summary>
    /// <param name="dto">Insumo a configurar, nuevo umbral mínimo en quintales y usuario Propietario solicitante.</param>
    [HttpPut("umbral")]
    [ProducesResponseType(typeof(Resultado<EstadoExistenciaInsumoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfigurarUmbralMinimo([FromBody] ConfigurarUmbralMinimoDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<EstadoExistenciaInsumoDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío.",
                new() { "Debe enviar los datos para configurar el umbral mínimo." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _monitoreoService.ConfigurarUmbralMinimoAsync(dto);
        return AterrizarRespuesta(resultado);
    }
}
