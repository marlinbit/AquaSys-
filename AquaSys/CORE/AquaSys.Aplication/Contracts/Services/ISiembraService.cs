using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la gestión de siembras de lotes de alevines (HU-02).
/// </summary>
public interface ISiembraService
{
    /// <summary>
    /// HU-02: Registra la recepción y siembra controlada de un lote de alevines en un estanque disponible.
    /// Ejecuta validaciones de capacidad física, densidad, costo y transacciones atómicas con auditoría.
    /// </summary>
    Task<Resultado<SiembraDetalleDto>> RegistrarSiembraAsync(CrearSiembraDto dto);

    /// <summary>
    /// HU-02: Consulta el historial de todos los lotes de siembra registrados.
    /// </summary>
    Task<Resultado<List<SiembraDetalleDto>>> ObtenerSiembrasAsync();

    /// <summary>
    /// HU-02: Obtiene el detalle de un lote de siembra por su identificador.
    /// </summary>
    Task<Resultado<SiembraDetalleDto>> ObtenerSiembraPorIdAsync(int id);

    /// <summary>
    /// HU-02: Obtiene el lote activo en cría de un estanque específico.
    /// </summary>
    Task<Resultado<SiembraDetalleDto>> ObtenerSiembraActivaPorEstanqueAsync(int estanqueId);

    /// <summary>
    /// HU-02: Actualiza datos operativos o estado del lote.
    /// </summary>
    Task<Resultado<SiembraDetalleDto>> ActualizarSiembraAsync(ActualizarSiembraDto dto);
}

