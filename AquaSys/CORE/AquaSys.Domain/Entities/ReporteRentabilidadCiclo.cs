using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Consolidado económico y productivo por ciclo y estanque exclusivo para el Propietario:
/// contrasta ingresos por ventas contra costos (alevines + alimento + insumos sanitarios),
/// calcula la utilidad neta en RD$ y % y el Factor de Conversión Alimenticia (FCA).
public class ReporteRentabilidadCiclo : BaseEntity
{
    [Required]
    public int LoteId { get; set; }
    public virtual Lote Lote { get; set; } = null!;

    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required]
    public DateTime FechaGeneracion { get; set; } = DateTime.Now;

    // Costos acumulados del ciclo 
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalAlevines { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalAlimentoConsumido { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalInsumosSanitarios { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalOperativoCiclo { get; set; }

    // Ingresos y rentabilidad 
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal IngresosTotalesPorVentas { get; set; }

    /// <summary>Utilidad neta = Ingresos por ventas - (Costo alevines + Costo alimento + Insumos sanitarios) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal UtilidadNetaRD { get; set; }

    /// <summary>Margen neto de ganancia expresado en porcentaje (HU-13, Escenario 1).</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal MargenRentabilidadPorcentaje { get; set; }

    // Factor de Conversión Alimenticia (FCA) (HU-13, Escenario 2; RN-09)
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalLibrasAlimentoConsumido { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalQuintalesAlimentoConsumido { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalLibrasBiomasaCosechada { get; set; }

    /// <summary>FCA = Libras totales de alimento consumido / Libras totales de pescado cosechado .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal FactorConversionAlimenticiaFCA { get; set; }

    /// <summary>Acceso exclusivo para el rol Propietario / Administrador .</summary>
    [Required]
    public int UsuarioPropietarioId { get; set; }
    public virtual Usuario UsuarioPropietario { get; set; } = null!;
}

