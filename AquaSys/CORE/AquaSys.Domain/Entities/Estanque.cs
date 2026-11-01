using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Representa cada uno de los 5 estanques circulares de geomembrana 
/// con malla antipájaros, capacidad física de 10,000 tilapias y siembra controlada de 3,000 .
public class Estanque : BaseEntity
{
    /// <summary>Código identificador único .</summary>
    [Required, MaxLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string TipoMaterial { get; set; } = "Circular de geomembrana";

    public bool TieneMallaAntipajaros { get; set; } = true;

    /// <summary>Capacidad física máxima instalada: 10,000 tilapias.</summary>
    public int CapacidadMaximaFisica { get; set; } = 10000;

    /// <summary>Densidad operativa controlada recomendada: 3,000 alevines por estanque.</summary>
    public int DensidadRecomendada { get; set; } = 3000;

    /// <summary>Estado operativo: "Disponible", "En cría" o "Mantenimiento" ).</summary>
    [Required, MaxLength(30)]
    public string Estado { get; set; } = "Disponible";

    /// <summary>Motivo obligatorio cuando el operario cambia el estado a "Mantenimiento" .</summary>
    [MaxLength(500)]
    public string? MotivoMantenimiento { get; set; }

    public DateTime? FechaUltimoMantenimiento { get; set; }

    /// <summary>Indicador visual de alerta en el panel general si se reporta falla de blower/oxigenación </summary>
    public bool AlertaOxigenacionActiva { get; set; } = false;

    // Propiedades de navegación
    public virtual ICollection<Lote> Lotes { get; set; } = new List<Lote>();
    public virtual ICollection<RegistroOxigenacion> RegistrosOxigenacion { get; set; } = new List<RegistroOxigenacion>();
    public virtual ICollection<RegistroAlimentacion> RegistrosAlimentacion { get; set; } = new List<RegistroAlimentacion>();
    public virtual ICollection<AplicacionSanitaria> AplicacionesSanitarias { get; set; } = new List<AplicacionSanitaria>();
    public virtual ICollection<MuestreoBiometrico> MuestreosBiometricos { get; set; } = new List<MuestreoBiometrico>();
    public virtual ICollection<Cosecha> Cosechas { get; set; } = new List<Cosecha>();
    public virtual ICollection<Venta> VentasOrigen { get; set; } = new List<Venta>();
    public virtual ICollection<ReporteRentabilidadCiclo> ReportesRentabilidad { get; set; } = new List<ReporteRentabilidadCiclo>();
}

