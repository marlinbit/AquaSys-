using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Bitácora diaria de raciones de alimento suministradas por horario, estanque y etapa,
/// con descuento automático del almacén en libras y soporte para medida en vasito (HU-03, RN-04, RN-05).
public class RegistroAlimentacion : BaseEntity
{
    [Required]
    public int LoteId { get; set; }
    public virtual Lote Lote { get; set; } = null!;

    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required]
    public int InsumoAlimentoId { get; set; }
    public virtual Insumo InsumoAlimento { get; set; } = null!;

    public int? PautaDosificacionId { get; set; }
    public virtual PautaDosificacionEtapa? PautaDosificacion { get; set; }

    [Required]
    public DateTime FechaAlimentacion { get; set; }

    /// <summary>Horario o toma del día (cada 2 horas.</summary>
    [Required]
    public TimeSpan HorarioToma { get; set; }

    /// <summary>Días de edad del lote al momento de la toma (FechaAlimentacion - FechaSiembra).</summary>
    public int DiasEdadLote { get; set; }

    /// <summary>Etapa del lote: "Etapa inicial", "Semana 1", "Semana 2", "Día 22 a 59", "Régimen intensivo (2+ meses)" </summary>
    [Required, MaxLength(60)]
    public string EtapaAlimentacion { get; set; } = string.Empty;

    /// <summary>Indica si la toma fue registrada mediante la medida dosificadora (vasito) en el primer mes .</summary>
    public bool UsaMedidaVasito { get; set; } = false;

    /// <summary>Número de vasitos suministrados cuando UsaMedidaVasito es true .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? NumeroMedidasVasito { get; set; }

    /// <summary>Equivalente en libras del vasito aplicado en la conversión </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? EquivalenteVasitoLibrasAplicado { get; set; }

    /// <summary>Ración recomendada por la guía de dosificación según los días de sembrado .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? RacionSugeridaLibras { get; set; }

    /// <summary>Libras reales servidas y descontadas del almacén (ej. 0.75 lb, 1.50 lb, 5.00 lb, 20.00 a 25.00 lb) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CantidadLibrasServidas { get; set; }

    /// <summary>Costo imputado de la ración en RD$ según el costo por libra del lote de alimento en almacén .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoRacionImputado { get; set; }

    [MaxLength(300)]
    public string? Observaciones { get; set; }

    [Required]
    public int UsuarioOperarioId { get; set; }
    public virtual Usuario UsuarioOperario { get; set; } = null!;
}

