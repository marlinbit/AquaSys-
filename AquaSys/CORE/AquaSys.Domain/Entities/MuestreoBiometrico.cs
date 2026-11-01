using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Registro de pesajes intermedios de un grupo representativo de tilapias para monitorear la curva de engorde
/// y verificar si el lote alcanzó el rango comercial óptimo de 0.50 a 1.25 lb sin descontar población 

    public class MuestreoBiometrico : BaseEntity
{
    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required]
    public int LoteId { get; set; }
    public virtual Lote Lote { get; set; } = null!;

    [Required]
    public DateTime FechaMuestreo { get; set; }

    public int DiasEdadLote { get; set; }

    /// <summary>Número de peces pesados en la muestra representativa (ej. 40 ejemplares).</summary>
    [Required]
    public int NumeroPecesMuestra { get; set; }

    /// <summary>Peso conjunto de la muestra en libras (ej. 32.00 lb) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal PesoConjuntoMuestraLibras { get; set; }

    /// <summary>Peso promedio unitario calculado: PesoConjunto / NumeroPeces (ej. 0.80 lb por pez) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal PesoPromedioUnitarioLibras { get; set; }

    /// <summary>Indica si el promedio está en el rango comercial óptimo de 0.50 a 1.25 lb.</summary>
    public bool DentroRangoComercialOptimo { get; set; }

    /// <summary>Activa el aviso de peso insuficiente cuando el promedio es menor a 0.50 lb .</summary>
    public bool AlertaPesoInsuficiente { get; set; }

    /// <summary>Ganancia de peso en libras respecto al muestreo anterior para evaluar evolución histórica </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? GananciaPesoRespectoAnteriorLb { get; set; }

    /// <summary>El muestreo intermedio devuelve los peces vivos al agua, por lo que no descuenta población </summary>
    public bool PecesDevueltosVivosAlAgua { get; set; } = true;

    [MaxLength(300)]
    public string? Observaciones { get; set; }

    [Required]
    public int UsuarioOperarioId { get; set; }
    public virtual Usuario UsuarioOperario { get; set; } = null!;
}

