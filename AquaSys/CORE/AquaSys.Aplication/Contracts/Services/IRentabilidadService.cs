using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para el Reporte Gerencial Consolidado de Rentabilidad Neta
/// y Factor de Conversión Alimenticia (FCA) por ciclo (HU-13 / RN-09).
/// Acceso exclusivo para el rol Propietario / Administrador.
/// </summary>
public interface IRentabilidadService
{
    /// <summary>
    /// Genera o recalcula el reporte consolidado de rentabilidad y FCA para un lote específico.
    /// </summary>
    Task<Resultado<ReporteRentabilidadDetalleDto>> GenerarReporteCicloAsync(GenerarReporteRentabilidadDto dto);

    /// <summary>
    /// Consulta el reporte consolidado de rentabilidad de un lote específico.
    /// </summary>
    Task<Resultado<ReporteRentabilidadDetalleDto>> ObtenerReportePorLoteAsync(int loteId, int usuarioSolicitanteId);

    /// <summary>
    /// Obtiene el listado histórico comparativo de todos los reportes de rentabilidad generados.
    /// </summary>
    Task<Resultado<List<ReporteRentabilidadDetalleDto>>> ObtenerHistorialReportesAsync(int usuarioSolicitanteId, int? estanqueId = null);

    /// <summary>
    /// Obtiene el consolidado financiero y productivo global de toda la granja.
    /// </summary>
    Task<Resultado<ResumenRentabilidadGranjaDto>> ObtenerResumenGlobalGranjaAsync(int usuarioSolicitanteId);
}
