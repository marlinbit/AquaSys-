using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// <summary>
/// Cuadre diario de ventas al finalizar la jornada, totalizando las libras e ingresos
/// de la modalidad viva, de la modalidad procesada y el gran total en RD$ 
public class CierreDiario : BaseEntity
{
    [Required, MaxLength(40)]
    public string CodigoCierre { get; set; } = string.Empty;

    [Required]
    public DateTime FechaJornada { get; set; }

    public DateTime FechaHoraCierre { get; set; } = DateTime.Now;

    public int TotalTransacciones { get; set; }

    // Totales Modalidad Viva 
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalLibrasModalidadViva { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalIngresosModalidadViva { get; set; }

    // Totales Modalidad Procesada / Fresca
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalLibrasModalidadProcesada { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal TotalIngresosModalidadProcesada { get; set; }

    // Gran Total Consolidado del Día 
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal GranTotalLibrasVendidas { get; set; }

    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal GranTotalIngresosRD { get; set; }

    [MaxLength(400)]
    public string? ObservacionesCuadre { get; set; }

    [Required]
    public int UsuarioResponsableId { get; set; }
    public virtual Usuario UsuarioResponsable { get; set; } = null!;

    public virtual ICollection<Venta> VentasIncluidas { get; set; } = new List<Venta>();
}

