using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para el Monitoreo de Existencias en Almacén y Alertas Preventivas
/// de Stock Mínimo (HU-10 / RN-05).
/// </summary>
public interface IMonitoreoAlmacenService
{
    /// <summary>
    /// Obtiene el panel consolidado de monitoreo en tiempo real del almacén en quintales y libras.
    /// </summary>
    Task<Resultado<PanelMonitoreoAlmacenDto>> ObtenerPanelMonitoreoAsync(string? categoria = null, bool soloConAlerta = false);

    /// <summary>
    /// Obtiene únicamente los insumos que presentan alerta activa ('Agotado', 'Stock Crítico' o 'Alerta Preventiva').
    /// </summary>
    Task<Resultado<List<EstadoExistenciaInsumoDto>>> ObtenerAlertasStockCriticoAsync();

    /// <summary>
    /// Obtiene el detalle de existencias y estado de alerta de un insumo específico.
    /// </summary>
    Task<Resultado<EstadoExistenciaInsumoDto>> ObtenerDetalleExistenciaInsumoAsync(int insumoId);

    /// <summary>
    /// Reconfigura el umbral mínimo preventivo en quintales/libras de un insumo (Exclusivo Propietario / Administrador).
    /// </summary>
    Task<Resultado<EstadoExistenciaInsumoDto>> ConfigurarUmbralMinimoAsync(ConfigurarUmbralMinimoDto dto);
}
