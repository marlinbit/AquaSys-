using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Domain.Entities;

/// <summary>
/// HU-15 / Escenario 3: Cola de sincronización incremental offline-first.
/// Garantiza idempotencia mediante TransaccionGuid para evitar transacciones duplicadas ante cortes de red.
/// </summary>
public class RegistroColaSincronizacion
{
    [Key]
    public int Id { get; set; }

    /// <summary>Identificador único universal para garantizar idempotencia en la sincronización.</summary>
    [Required]
    public Guid TransaccionGuid { get; set; } = Guid.NewGuid();

    [Required, MaxLength(60)]
    public string Modulo { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string TipoOperacion { get; set; } = string.Empty;

    /// <summary>Datos estructurados de la transacción generada en la operación local de Neyba.</summary>
    [Required]
    public string PayloadJson { get; set; } = "{}";

    [Required]
    public DateTime FechaRegistroLocal { get; set; } = DateTime.Now;

    public bool Sincronizado { get; set; } = false;

    public DateTime? FechaSincronizacion { get; set; }

    [MaxLength(200)]
    public string? DestinoSincronizacion { get; set; }
}

