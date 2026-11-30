using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la consulta de la guía de dosificación sugerida según la edad y etapa del lote (HU-04, RN-04).
/// </summary>
public interface IDosificacionService
{
    /// <summary>
    /// HU-04: Consulta la guía de dosificación sugerida para un estanque según los días transcurridos desde la siembra de su lote activo.
    /// Valida: Semana 1 (0.75 lb), Semana 2 (1.50 lb), Día 22 (cambio a 5 lb) y Mes 2+ (régimen intensivo de 20 a 25 lb).
    /// </summary>
    Task<Resultado<GuiaDosificacionEstanqueDto>> ObtenerGuiaDosificacionEstanqueAsync(int estanqueId);

    /// <summary>
    /// HU-04: Consulta el catálogo completo de las pautas de alimentación escalonadas configuradas en Granja Santana.
    /// </summary>
    Task<Resultado<List<PautaDosificacionCatalogoDto>>> ObtenerCatalogoPautasAsync();

    /// <summary>
    /// HU-04: Obtiene el resumen de dosificación sugerida para el día de hoy en todos los estanques de la granja.
    /// </summary>
    Task<Resultado<List<GuiaDosificacionEstanqueDto>>> ObtenerResumenDosificacionTodosEstanquesAsync();

    /// <summary>
    /// HU-04: Simula o calcula la pauta recomendada a partir de los días de edad o fecha de siembra hipotética.
    /// </summary>
    Task<Resultado<SimulacionDosificacionDto>> SimularPautaDosificacionAsync(SimularPautaDosificacionDto dto);
}
