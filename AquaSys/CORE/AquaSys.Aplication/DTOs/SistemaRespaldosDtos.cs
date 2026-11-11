using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de solicitud para generar un respaldo comprimido e íntegro (HU-15 / Escenario 2).
/// </summary>
public class GenerarRespaldoRequestDto
{
    /// <summary>Tipo de destino del respaldo: 'DiscoLocal' o 'MemoriaUSB'.</summary>
    /// <example>DiscoLocal</example>
    [Required(ErrorMessage = "Debe especificar el tipo de destino ('DiscoLocal' o 'MemoriaUSB').")]
    [JsonPropertyName("tipoDestino")]
    public string TipoDestino { get; set; } = "DiscoLocal";

    /// <summary>Letra de la unidad USB en caso de seleccionar 'MemoriaUSB' (ej. 'E', 'F'). Validada de forma segura.</summary>
    /// <example>E</example>
    [MaxLength(10, ErrorMessage = "La letra de unidad no puede superar 10 caracteres.")]
    [JsonPropertyName("letraUnidadUSB")]
    public string? LetraUnidadUSB { get; set; }

    /// <summary>Descripción opcional del motivo o momento del respaldo.</summary>
    /// <example>Respaldo preventivo semanal antes de cierre.</example>
    [MaxLength(400, ErrorMessage = "La descripción no puede superar 400 caracteres.")]
    [JsonPropertyName("descripcion")]
    public string? Descripcion { get; set; }

    /// <summary>Identificador del usuario. Solo el rol Propietario / Administrador (Usuario #1) está autorizado.</summary>
    /// <example>1</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 1;
}

/// <summary>
/// DTO de respuesta con el resumen técnico y criptográfico del respaldo generado (HU-15).
/// Oculta rutas absolutas sensibles del sistema operativo y servidores de base de datos.
/// </summary>
public class RespaldoResumenDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("fechaHoraRespaldo")]
    public DateTime FechaHoraRespaldo { get; set; }

    [JsonPropertyName("tipoRespaldo")]
    public string TipoRespaldo { get; set; } = string.Empty;

    [JsonPropertyName("nombreArchivo")]
    public string NombreArchivo { get; set; } = string.Empty;

    [JsonPropertyName("tamanoBytes")]
    public long TamanoBytes { get; set; }

    [JsonPropertyName("tamanoFormateado")]
    public string TamanoFormateado { get; set; } = string.Empty;

    /// <summary>Hash criptográfico SHA-256 para verificación de integridad contra corrupción de datos.</summary>
    [JsonPropertyName("hashIntegridad")]
    public string HashIntegridad { get; set; } = string.Empty;

    [JsonPropertyName("verificacionIntegridadExitosa")]
    public bool VerificacionIntegridadExitosa { get; set; }

    [JsonPropertyName("registrosExportados")]
    public int RegistrosExportados { get; set; }

    [JsonPropertyName("estado")]
    public string Estado { get; set; } = "Completado";

    /// <summary>Ruta segura relativa para descarga sin exponer el sistema de archivos del servidor.</summary>
    [JsonPropertyName("rutaRelativaSegura")]
    public string RutaRelativaSegura { get; set; } = string.Empty;

    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [JsonPropertyName("nombreAdministrador")]
    public string NombreAdministrador { get; set; } = string.Empty;
}

/// <summary>
/// DTO con el resultado de la sincronización incremental sin duplicados (HU-15 / Escenario 3).
/// </summary>
public class ResultadoSincronizacionDto
{
    [JsonPropertyName("sincronizacionExitosa")]
    public bool SincronizacionExitosa { get; set; }

    [JsonPropertyName("totalRegistrosSincronizados")]
    public int TotalRegistrosSincronizados { get; set; }

    [JsonPropertyName("registrosPendientesRestantes")]
    public int RegistrosPendientesRestantes { get; set; }

    [JsonPropertyName("fechaHoraEjecucion")]
    public DateTime FechaHoraEjecucion { get; set; } = DateTime.Now;

    [JsonPropertyName("mensaje")]
    public string Mensaje { get; set; } = string.Empty;

    [JsonPropertyName("archivoPaqueteSincronizacion")]
    public string? ArchivoPaqueteSincronizacion { get; set; }

    [JsonPropertyName("destino")]
    public string Destino { get; set; } = "Paquete Local Exportable (Neyba)";

    [JsonPropertyName("detallesPorModulo")]
    public Dictionary<string, int> DetallesPorModulo { get; set; } = new();
}

/// <summary>
/// DTO de estado de operación local sin conexión (HU-15 / Escenario 1 / RNF-02).
/// Refleja fielmente la arquitectura 100% local contra SQL Server en Neyba.
/// </summary>
public class EstadoOperacionLocalDto
{
    [JsonPropertyName("modoOperacion")]
    public string ModoOperacion { get; set; } = "Modo Local Autónomo (Sin Nube)";

    [JsonPropertyName("baseDatosLocal")]
    public string BaseDatosLocal { get; set; } = "SQL Server Local (AquaSysDB)";

    [JsonPropertyName("tieneServidorNubeConfigurado")]
    public bool TieneServidorNubeConfigurado { get; set; } = false;

    /// <summary>Indica si el equipo local detecta salida/conectividad a internet (HU-15 / Escenario 1).</summary>
    [JsonPropertyName("tieneConexionInternet")]
    public bool TieneConexionInternet { get; set; } = false;

    [JsonPropertyName("ubicacionGranja")]
    public string UbicacionGranja { get; set; } = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco";

    [JsonPropertyName("registrosPendientesSincronizacion")]
    public int RegistrosPendientesSincronizacion { get; set; }

    [JsonPropertyName("totalRespaldosRealizados")]
    public int TotalRespaldosRealizados { get; set; }

    [JsonPropertyName("fechaUltimoRespaldo")]
    public DateTime? FechaUltimoRespaldo { get; set; }

    [JsonPropertyName("fechaUltimaSincronizacion")]
    public DateTime? FechaUltimaSincronizacion { get; set; }

    [JsonPropertyName("carpetaPaquetesSincronizacion")]
    public string CarpetaPaquetesSincronizacion { get; set; } = "Sincronizaciones_AquaSys";

    [JsonPropertyName("espacioDisponibleLocalMb")]
    public long EspacioDisponibleLocalMb { get; set; }

    [JsonPropertyName("unidadesRemoviblesDetectadas")]
    public List<string> UnidadesRemoviblesDetectadas { get; set; } = new();
}
