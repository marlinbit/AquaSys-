using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Clasificación de cosecha (al cierre del ciclo de 6 a 7 meses o parcial), separando la biomasa comercial apta
/// (0.50 a 1.25 lb) del rechazo (< 0.50 lb), cuantificando merma y habilitando libras para la venta .
    public class Cosecha : BaseEntity
{
    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required]
    public int LoteId { get; set; }
    public virtual Lote Lote { get; set; } = null!;

    [Required]
    public DateTime FechaCosecha { get; set; }

    /// <summary>Soporta cosechas parciales o totales del estanque .</summary>
    [Required, MaxLength(30)]
    public string TipoCosecha { get; set; } = "Total"; // "Parcial" o "Total"

    public int PoblacionInicialReferencia { get; set; } = 3000;

    // Biomasa comercial apta (0.50 a 1.25 lb)
    [Required]
    public int EjemplaresComercialesAptos { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal LibrasBiomasaComercialApta { get; set; }

    // Ejemplares de rechazo (< 0.50 lb) 
    [Required]
    public int EjemplaresRechazo { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal LibrasBiomasaRechazo { get; set; }

    // Totales cosechados
    public int TotalEjemplaresCosechados { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal TotalLibrasCosechadas { get; set; }

    // Indicadores porcentuales consolidados 
    [Column(TypeName = "decimal(12,2)")]
    public decimal PorcentajeBiomasaComercial { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal TasaRechazoPorcentaje { get; set; }

    /// <summary>Diferencia de ejemplares frente a los 3,000 alevines iniciales sembrados .</summary>
    public int MermaEjemplares { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal PorcentajeMerma { get; set; }

    // Acreditación para el punto de venta y cierre de ciclo (HU-08, Escenario 2 y 3)
    /// <summary>Libras acreditadas al stock de despacho listas para vender</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal LibrasHabilitadasParaVenta { get; set; }

    /// <summary>Saldo actual de libras disponibles de esta cosecha tras descontar ventas realizadas .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal LibrasDisponiblesActuales { get; set; }

    /// <summary>Confirma el cierre definitivo del ciclo del lote y libera el estanque .</summary>
    public bool ConfirmaCierreCiclo { get; set; } = false;

    /// <summary>Estado al que pasa el estanque tras el cierre: "Mantenimiento" o "Disponible" .</summary>
    [MaxLength(30)]
    public string? NuevoEstadoEstanque { get; set; }

    [MaxLength(300)]
    public string? Observaciones { get; set; }

    [Required]
    public int UsuarioResponsableId { get; set; }
    public virtual Usuario UsuarioResponsable { get; set; } = null!;

    public virtual ICollection<Venta> VentasDespachadas { get; set; } = new List<Venta>();
}

