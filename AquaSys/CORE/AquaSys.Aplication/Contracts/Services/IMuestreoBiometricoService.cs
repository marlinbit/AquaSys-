using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para el registro y monitoreo biométrico de peso promedio por estanque y lote (HU-07, RN-07).
/// </summary>
public interface IMuestreoBiometricoService
{
    /// <summary>
    /// HU-07: Registra un pesaje intermedio representativo, calcula el peso promedio unitario,
    /// evalúa el rango comercial óptimo (0.50 a 1.25 lb) y calcula la evolución respecto al muestreo anterior.
    /// Garantiza que la población del lote permanezca intacta (peces devueltos vivos al agua).
    /// </summary>
    Task<Resultado<MuestreoBiometricoDetalleDto>> RegistrarMuestreoAsync(RegistrarMuestreoBiometricoDto dto);

    /// <summary>
    /// HU-07: Consulta el historial de muestreos biométricos con filtros opcionales por estanque, lote o rango de fechas.
    /// </summary>
    Task<Resultado<List<MuestreoBiometricoDetalleDto>>> ObtenerHistorialAsync(int? estanqueId = null, int? loteId = null, DateTime? fechaInicio = null, DateTime? fechaFin = null);

    /// <summary>
    /// HU-07: Obtiene el detalle de un muestreo biométrico específico por su identificador.
    /// </summary>
    Task<Resultado<MuestreoBiometricoDetalleDto>> ObtenerPorIdAsync(int id);

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y ganancia acumulada de peso del lote activo de un estanque.
    /// </summary>
    Task<Resultado<HistorialMuestreoLoteDto>> ObtenerEvolucionPorEstanqueAsync(int estanqueId);

    /// <summary>
    /// HU-07 Escenario 3: Consulta la evolución cronológica y ganancia acumulada de peso de un lote específico.
    /// </summary>
    Task<Resultado<HistorialMuestreoLoteDto>> ObtenerEvolucionPorLoteAsync(int loteId);
}

