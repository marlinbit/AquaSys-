using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Registro de tratamientos sanitarios y desparasitantes disueltos directamente en el agua del estanque
/// ante signos de estrés o anomalías virales o bacterianas en la inspección visual diaria.
public class AplicacionSanitaria : BaseEntity
{
    // ... tus propiedades actuales

    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required]
    public int LoteId { get; set; }
    public virtual Lote Lote { get; set; } = null!;

    [Required]
    public int InsumoSanitarioId { get; set; }
    public virtual Insumo InsumoSanitario { get; set; } = null!;

    [Required]
    public DateTime FechaHoraAplicacion { get; set; }

    /// <summary>Tipo de hallazgo en inspección visual: "Signos de estrés", "Anomalía viral", "Anomalía bacteriana".</summary>
    [Required, MaxLength(80)]
    public string TipoAnomaliaDetectada { get; set; } = string.Empty;

    /// <summary>Descripción obligatoria del síntoma observado en los peces.</summary>
    [Required, MaxLength(500)]
    public string SintomaObservado { get; set; } = string.Empty;

    /// <summary>Dosis aplicada disuelta directamente en el agua del estanque afectado.</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal DosisAplicada { get; set; }

    [Required, MaxLength(30)]
    public string UnidadMedida { get; set; } = "Libras";

    [Required, MaxLength(100)]
    public string MetodoAplicacion { get; set; } = "Disuelto directamente en el agua del estanque";

    /// <summary>Costo monetario del insumo sanitario descontado para el cálculo de utilidad neta </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoTratamientoImputado { get; set; }

    [MaxLength(300)]
    public string? Observaciones { get; set; }

    [Required]
    public int UsuarioOperarioId { get; set; }
    public virtual Usuario UsuarioOperario { get; set; } = null!;
}

