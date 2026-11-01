using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Catálogo parametrizado de las pautas de alimentación escalonada según la edad del lote en días:
/// (1) Etapa inicial: días 1-21 con vasito (~15 lb/mes); Semana 1: 0.75 lb; Semana 2: 1.5 lb;
/// (2) Cambio día 22: 5 lb hasta los 2 meses (días 22-59);
/// (3) Régimen intensivo desde los 2 meses (60+ días): 20 a 25 lb cada 2 horas 
    public class PautaDosificacionEtapa : BaseEntity
{
    [Required, MaxLength(30)]
    public string CodigoPauta { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string NombreEtapa { get; set; } = string.Empty;

    /// <summary>Tipo de alimento requerido: "Iniciador", "Crecimiento" o "Engorde" ).</summary>
    [Required, MaxLength(40)]
    public string TipoAlimentoRequerido { get; set; } = string.Empty;

    public int DiaInicioCiclo { get; set; }
    public int DiaFinCiclo { get; set; }

    /// <summary>Frecuencia en horas entre cada toma (estándar: cada 2 horas).</summary>
    public int FrecuenciaHoras { get; set; } = 2;

    [Column(TypeName = "decimal(12,2)")]
    public decimal RacionMinimaLibras { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal RacionMaximaLibras { get; set; }

    /// <summary>Consumo mensual estimado por estanque (ej. ~15 lb al mes en etapa inicial) .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal? ConsumoMensualAproximadoLibras { get; set; }

    public bool AplicaMedidaVasito { get; set; } = false;

    /// <summary>Descripción operativa mostrada al encargado (ej. "Alimento iniciador cada 2 horas (aprox. 15 lb al mes)") .</summary>
    [Required, MaxLength(300)]
    public string IndicacionOperativa { get; set; } = string.Empty;

    public bool Activa { get; set; } = true;
}

