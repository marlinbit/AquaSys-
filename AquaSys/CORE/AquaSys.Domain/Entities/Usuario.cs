using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Cuentas de usuario con los 3 roles de la granja ("Encargado de Crianza", "Encargado de Ventas",
/// "Propietario / Administrador"), clave con hash seguro (bcrypt/Argon2) y bloqueo tras 5 intentos fallidos .
public class Usuario : BaseEntity
{
    [Required, MaxLength(120)]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string NombreUsuario { get; set; } = string.Empty;

    /// <summary>Contraseña almacenada con hash seguro bcrypt o Argon2</summary>
    [Required, MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary> Algoritmo empleado: "bcrypt" o "Argon2" </summary>
    [Required, MaxLength(20)]
    public string AlgoritmoHash { get; set; } = "bcrypt";

    /// <summary>
    /// Rol asignado: "Propietario / Administrador", "Encargado de Crianza" o "Encargado de Ventas" .
    /// </summary>
    [Required, MaxLength(50)]
    public string Rol { get; set; } = string.Empty;

    /// <summary>Departamento asociado  (Producción y Crianza, Ventas y Despacho, Gestión Administrativa).</summary>
    [Required, MaxLength(100)]
    public string Departamento { get; set; } = string.Empty;

    // Control de seguridad y bloqueo por intentos fallidos
    /// <summary>Contador de intentos de inicio de sesión fallidos consecutivos .</summary>
    public int IntentosFallidosConsecutivos { get; set; } = 0;

    /// <summary>Límite máximo permitido antes de bloquear la cuenta: 5 intentos .</summary>
    public int MaximoIntentosPermitidos { get; set; } = 5;

    /// <summary>Indica si la cuenta fue bloqueada temporalmente tras 5 intentos fallidos .</summary>
    public bool CuentaBloqueada { get; set; } = false;

    public DateTime? FechaHoraBloqueo { get; set; }

    /// <summary>Notificación enviada al Propietario cuando ocurre un bloqueo por intentos fallidos .</summary>
    public bool NotificacionBloqueoEnviadaPropietario { get; set; } = false;

    public int? DesbloqueadoPorPropietarioId { get; set; }
    public DateTime? FechaUltimoAccesoExitoso { get; set; }

    public bool Activo { get; set; } = true;

    // Propiedades de navegación
    public virtual ICollection<BitacoraAuditoria> RegistrosAuditoria { get; set; } = new List<BitacoraAuditoria>();
    public virtual ICollection<RespaldoDatos> RespaldosEjecutados { get; set; } = new List<RespaldoDatos>();
}

