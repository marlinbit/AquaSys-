using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la gestión del registro diario de alimentación y descuento de almacén (HU-03).
/// </summary>
public interface IAlimentacionService
{
    /// <summary>
    /// HU-03: Registra una dosis de alimento suministrada a un estanque activo,
    /// actualiza el consumo acumulado del lote y descuenta automáticamente las libras del inventario en almacén en una transacción atómica.
    /// </summary>
    Task<Resultado<RacionDetalleDto>> RegistrarRacionAsync(RegistrarRacionDto dto);

    /// <summary>
    /// HU-03: Consulta el listado de raciones registradas para un estanque específico, opcionalmente filtradas por fecha.
    /// </summary>
    Task<Resultado<List<RacionDetalleDto>>> ObtenerRacionesPorEstanqueAsync(int estanqueId, DateTime? fecha = null);

    /// <summary>
    /// HU-03: Consulta el listado de raciones registradas para un lote específico.
    /// </summary>
    Task<Resultado<List<RacionDetalleDto>>> ObtenerRacionesPorLoteAsync(int loteId);

    /// <summary>
    /// HU-03: Obtiene el consumo acumulado de alimento (diario de hoy, mensual y total del lote activo) para un estanque.
    /// </summary>
    Task<Resultado<ConsumoAcumuladoEstanqueDto>> ObtenerConsumoAcumuladoAsync(int estanqueId);

    /// <summary>
    /// HU-03 / RN-04: Obtiene la pauta de alimentación sugerida para el estanque según la edad en días de su lote activo.
    /// </summary>
    Task<Resultado<PautaSugeridaDto>> ObtenerPautaSugeridaAsync(int estanqueId);

    /// <summary>
    /// HU-03: Consulta el historial general de raciones con filtros opcionales.
    /// </summary>
    Task<Resultado<List<RacionDetalleDto>>> ObtenerHistorialRacionesAsync(int? estanqueId = null, int? loteId = null, DateTime? fecha = null);

    /// <summary>
    /// HU-03: Modifica o corrige una ración registrada erróneamente, ajustando la diferencia de libras en almacén y en el lote.
    /// </summary>
    Task<Resultado<RacionDetalleDto>> ActualizarRacionAsync(ActualizarRacionDto dto);

    /// <summary>
    /// HU-03: Elimina o anula una ración registrada por error, reintegrando automáticamente las libras al inventario en almacén
    /// y deduciéndolas del consumo acumulado del lote.
    /// </summary>
    Task<Resultado> EliminarRacionAsync(int id, int usuarioId);
}

