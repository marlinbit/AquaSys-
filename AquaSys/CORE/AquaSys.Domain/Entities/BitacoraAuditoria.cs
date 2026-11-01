using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// <summary>
/// Bitácora inalterable (solo adición; prohibido borrar registros) de quién, cuándo y qué
/// registró o modificó en siembras, raciones, almacén, sanidad, cosechas y ventas .

public class BitacoraAuditoria : BaseEntity
{
    [Required]
    public DateTime FechaHoraEvento { get; set; } = DateTime.Now;

    [Required]
    public int UsuarioId { get; set; }
    public virtual Usuario Usuario { get; set; } = null!;

    [Required, MaxLength(50)]
    public string RolUsuarioEnEvento { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Modulo { get; set; } = string.Empty;

    /// <summary>Tipo de operación crítica: "Siembra", "Ración", "CompraQuintales", "AplicaciónSanitaria", "Cosecha", "Venta", "Seguridad" .</summary>
    [Required, MaxLength(80)]
    public string TipoOperacion { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string EntidadAfectada { get; set; } = string.Empty;

    public int? RegistroAfectadoId { get; set; }

    [Required, MaxLength(1000)]
    public string DescripcionOperacion { get; set; } = string.Empty;

    public string? ValoresAnterioresJson { get; set; }
    public string? ValoresNuevosJson { get; set; }

    /// <summary> Bitácora de solo adición; prohibido borrar registros.</summary>
    public bool EsInalterable { get; set; } = true;

}

