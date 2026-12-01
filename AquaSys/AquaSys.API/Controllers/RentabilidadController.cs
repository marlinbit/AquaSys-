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
/// HU-13: Controlador gerencial para el Reporte Consolidado de Rentabilidad Neta
/// y Factor de Conversión Alimenticia (FCA) por ciclo (RN-09).
/// Acceso exclusivo para el rol Propietario / Administrador (RN-10).
/// </summary>
[Route("api/[controller]")]
public class RentabilidadController : BaseApiController
{
    private const int UsuarioPropietarioPorDefecto = 1;
    private readonly IRentabilidadService _rentabilidadService;

    public RentabilidadController(IRentabilidadService rentabilidadService)
    {
        _rentabilidadService = rentabilidadService;
    }

    /// <summary>
    /// HU-13: Genera o recalcula el reporte consolidado de rentabilidad neta (RD$ y %) y FCA de un lote específico (RN-09).
    /// </summary>
    /// <param name="dto">Identificador del lote y del usuario Propietario / Administrador solicitante.</param>
    /// <response code="201">Reporte de rentabilidad generado por primera vez para el lote.</response>
    /// <response code="200">Reporte de rentabilidad existente recalculado exitosamente.</response>
    /// <response code="400">Si el lote no tiene biomasa cosechada para calcular el FCA (RN-09) o los datos son inválidos.</response>
    /// <response code="403">Si el usuario solicitante no tiene rol Propietario / Administrador.</response>
    /// <response code="404">Si el lote no existe.</response>
    [HttpPost("generar")]
    [ProducesResponseType(typeof(Resultado<ReporteRentabilidadDetalleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(Resultado<ReporteRentabilidadDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerarReporteCiclo([FromBody] GenerarReporteRentabilidadDto dto)
    {
        if (dto == null)
        {
            return AterrizarRespuesta(Resultado<ReporteRentabilidadDetalleDto>.Falla(
                "El cuerpo de la solicitud no puede estar vacío.",
                new() { "Debe proporcionar los datos para generar el reporte de rentabilidad." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _rentabilidadService.GenerarReporteCicloAsync(dto);
        return AterrizarRespuesta(resultado, resultado.CodigoEstado);
    }

    /// <summary>
    /// HU-13: Consulta el reporte consolidado de rentabilidad y FCA de un lote específico.
    /// </summary>
    /// <param name="loteId">Identificador del lote.</param>
    /// <param name="usuarioId">Identificador del Propietario / Administrador solicitante (por defecto 1).</param>
    [HttpGet("lote/{loteId:int}")]
    [ProducesResponseType(typeof(Resultado<ReporteRentabilidadDetalleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerReportePorLote(int loteId, [FromQuery] int usuarioId = UsuarioPropietarioPorDefecto)
    {
        if (loteId <= 0)
        {
            return AterrizarRespuesta(Resultado<ReporteRentabilidadDetalleDto>.Falla(
                "El identificador del lote debe ser un número entero mayor a cero.",
                new() { "ID de lote no válido." },
                StatusCodes.Status400BadRequest));
        }

        var resultado = await _rentabilidadService.ObtenerReportePorLoteAsync(loteId, usuarioId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-13: Consulta el historial comparativo de reportes de rentabilidad generados en la granja.
    /// </summary>
    /// <param name="usuarioId">Identificador del Propietario / Administrador solicitante (por defecto 1).</param>
    /// <param name="estanqueId">Filtro opcional por estanque.</param>
    [HttpGet]
    [ProducesResponseType(typeof(Resultado<List<ReporteRentabilidadDetalleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObtenerHistorialReportes(
        [FromQuery] int usuarioId = UsuarioPropietarioPorDefecto,
        [FromQuery] int? estanqueId = null)
    {
        var resultado = await _rentabilidadService.ObtenerHistorialReportesAsync(usuarioId, estanqueId);
        return AterrizarRespuesta(resultado);
    }

    /// <summary>
    /// HU-13: Obtiene el consolidado financiero global (ingresos, costos, utilidad neta y FCA ponderado) de toda la piscigranja.
    /// </summary>
    /// <param name="usuarioId">Identificador del Propietario / Administrador solicitante (por defecto 1).</param>
    [HttpGet("resumen-granja")]
    [ProducesResponseType(typeof(Resultado<ResumenRentabilidadGranjaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObtenerResumenGlobalGranja([FromQuery] int usuarioId = UsuarioPropietarioPorDefecto)
    {
        var resultado = await _rentabilidadService.ObtenerResumenGlobalGranjaAsync(usuarioId);
        return AterrizarRespuesta(resultado);
    }
}
