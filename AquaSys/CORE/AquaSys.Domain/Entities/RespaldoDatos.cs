using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Historial de copias de respaldo comprimidas e íntegras hacia disco local o memoria USB
/// y sincronización periódica de registros pendientes sin duplicar transacciones .
public class RespaldoDatos : BaseEntity
{

    [Required]
    public DateTime FechaHoraRespaldo { get; set; } = DateTime.Now;

    /// <summary>Tipo de operación: "Respaldo Local", "Respaldo Memoria USB" o "Sincronización Externa" .</summary>
    [Required, MaxLength(50)]
    public string TipoRespaldo { get; set; } = "Respaldo Memoria USB";

    /// <summary>Ruta del archivo comprimido exportado (disco local, unidad USB o almacenamiento externo) .</summary>
    [Required, MaxLength(500)]
    public string RutaDestinoArchivo { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string NombreArchivoComprimido { get; set; } = string.Empty;

    public bool ArchivoComprimido { get; set; } = true;

    /// <summary>Hash de verificación (SHA-256) para garantizar que el respaldo esté íntegro .</summary>
    [Required, MaxLength(128)]
    public string HashIntegridad { get; set; } = string.Empty;

    public bool VerificacionIntegridadExitosa { get; set; } = true;

    /// <summary>Cantidad de registros pendientes sincronizados sin duplicar transacciones .</summary>
    public int RegistrosPendientesSincronizados { get; set; } = 0;

    /// <summary>Estado: "Completado", "En progreso", "Fallido".</summary>
    [Required, MaxLength(30)]
    public string Estado { get; set; } = "Completado";

    [MaxLength(400)]
    public string? Observaciones { get; set; }

    /// <summary>Restringe la generación de respaldos al rol Propietario / Administrador </summary>
    [Required]
    public int UsuarioAdministradorId { get; set; }
    public virtual Usuario UsuarioAdministrador { get; set; } = null!;
}
