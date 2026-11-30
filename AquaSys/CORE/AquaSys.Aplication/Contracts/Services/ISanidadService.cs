using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la gestión de aplicaciones sanitarias y desparasitantes en estanques activos (HU-06, RN-06).
/// </summary>
public interface ISanidadService
{
    /// <summary>
    /// HU-06: Registra un tratamiento sanitario o desparasitante disuelto directamente en el agua,
    /// descuenta la dosis de las existencias del almacén e imputa el costo al lote en cría en una transacción atómica.
    /// </summary>
    Task<Resultado<AplicacionSanitariaDetalleDto>> RegistrarAplicacionAsync(RegistrarAplicacionSanitariaDto dto);

    /// <summary>
    /// HU-06: Consulta el historial de aplicaciones sanitarias registradas con filtros opcionales por estanque, lote o rango de fechas.
    /// </summary>
    Task<Resultado<List<AplicacionSanitariaDetalleDto>>> ObtenerHistorialAsync(int? estanqueId = null, int? loteId = null, DateTime? fechaInicio = null, DateTime? fechaFin = null);

    /// <summary>
    /// HU-06 Escenario 3: Consulta cronológica completa de todos los tratamientos sanitarios recibidos por un lote específico antes de su cosecha.
    /// </summary>
    Task<Resultado<ResumenSanitarioLoteDto>> ObtenerHistorialPorLoteAsync(int loteId);

    /// <summary>
    /// HU-06: Consulta el listado de insumos sanitarios y desparasitantes disponibles en el almacén con su stock actual.
    /// </summary>
    Task<Resultado<List<InsumoSanitarioDisponibleDto>>> ObtenerInsumosSanitariosDisponiblesAsync();

    /// <summary>
    /// HU-06: Anula una aplicación sanitaria registrada por error, reintegrando las libras al almacén y revirtiendo el costo acumulado en el lote.
    /// </summary>
    Task<Resultado> AnularAplicacionAsync(int id, int usuarioId, string motivoAnulacion);
}
