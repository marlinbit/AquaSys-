using System.Collections.Generic;
using System.Threading.Tasks;
using AquaSys.Aplication.DTOs;
using AquaSys.Aplication.Result;

namespace AquaSys.Aplication.Contracts.Services;

/// <summary>
/// Contrato de servicio para la operación local sin conexión, generación de respaldos comprimidos y sincronización periódica (HU-15).
/// </summary>
public interface IRespaldoSincronizacionService
{
    /// <summary>
    /// HU-15 / Escenario 1: Consulta el estado operativo del sistema local en Neyba, conectividad y pendientes de sincronización.
    /// </summary>
    Task<Resultado<EstadoOperacionLocalDto>> ObtenerEstadoOperativoAsync();

    /// <summary>
    /// HU-15 / Escenario 2: Genera un respaldo íntegro y comprimido (.zip) con hash SHA-256 hacia disco local o memoria USB.
    /// </summary>
    Task<Resultado<RespaldoResumenDto>> GenerarRespaldoAsync(GenerarRespaldoRequestDto dto);

    /// <summary>
    /// HU-15 / Escenario 2: Obtiene el listado histórico de respaldos generados.
    /// </summary>
    Task<Resultado<List<RespaldoResumenDto>>> ObtenerHistorialRespaldosAsync();

    /// <summary>
    /// HU-15 / Escenario 2: Obtiene la ruta física segura y nombre del archivo para su descarga directa.
    /// </summary>
    Task<(bool Exito, string? RutaArchivo, string? NombreArchivo, string Mensaje)> ObtenerArchivoParaDescargaAsync(int id);

    /// <summary>
    /// HU-15 / Escenario 3: Ejecuta la sincronización incremental de registros pendientes garantizando idempotencia por TransaccionGuid.
    /// </summary>
    Task<Resultado<ResultadoSincronizacionDto>> SincronizarAsync(int usuarioId = 1);

    /// <summary>
    /// HU-15 / Escenario 3: Encola una transacción offline para posterior sincronización.
    /// </summary>
    Task EncolarTransaccionAsync(string modulo, string tipoOperacion, object payload);
}

