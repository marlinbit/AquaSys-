using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la clasificación de cosecha final, biomasa comercial apta y cálculo de tasa de rechazo (HU-08 / RN-07).
/// </summary>
public interface ICosechaService
{
    /// <summary>
    /// HU-08: Registra la cosecha de un lote (parcial o total), separa la biomasa apta (0.50 a 1.25 lb)
    /// frente a los ejemplares de rechazo (< 0.50 lb), calcula los porcentajes comerciales, tasa de rechazo
    /// y merma frente a la siembra inicial, acredita biomasa para venta y gestiona la liberación del estanque.
    /// </summary>
    Task<Resultado<CosechaDetalleDto>> RegistrarCosechaAsync(RegistrarCosechaDto dto);

    /// <summary>
    /// HU-08: Obtiene el historial de cosechas realizadas con filtros opcionales por estanque, lote o rango de fechas.
    /// </summary>
    Task<Resultado<List<CosechaDetalleDto>>> ObtenerHistorialAsync(int? estanqueId = null, int? loteId = null, DateTime? fechaInicio = null, DateTime? fechaFin = null);

    /// <summary>
    /// HU-08: Obtiene el detalle de una cosecha específica por su identificador.
    /// </summary>
    Task<Resultado<CosechaDetalleDto>> ObtenerPorIdAsync(int id);

    /// <summary>
    /// HU-08: Obtiene el resumen histórico consolidado de cosechas para un lote (aptos, rechazo, merma, saldo de venta).
    /// </summary>
    Task<Resultado<ResumenCosechasLoteDto>> ObtenerResumenPorLoteAsync(int loteId);

    /// <summary>
    /// HU-08 Escenario 2 / HU-11: Consulta el saldo total de biomasa comercial apta disponible para el punto de venta.
    /// </summary>
    Task<Resultado<decimal>> ObtenerBiomasaDisponibleParaVentaAsync(int? estanqueId = null);
}
