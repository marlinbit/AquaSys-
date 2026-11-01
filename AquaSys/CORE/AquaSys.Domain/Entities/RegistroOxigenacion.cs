using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Registro diario e histórico de la supervisión del cuarto de máquinas, sopladores (blowers),
/// aireadores y paletas de difusión hacia los 5 estanques ).
public class RegistroOxigenacion : BaseEntity
{
    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    public int? LoteId { get; set; }
    public virtual Lote? Lote { get; set; }

    [Required]
    public DateTime FechaHoraChequeo { get; set; }

    /// <summary>Estado operativo: "Óptimo / Flujo continuo" o "Alerta / Anomalía" (.</summary>
    [Required, MaxLength(50)]
    public string EstadoOperativo { get; set; } = "Óptimo / Flujo continuo";

    /// <summary>Equipo verificado: "Soplador (Blower)", "Aireador / Paleta de difusión", "Flujo general"</summary>
    [Required, MaxLength(80)]
    public string EquipoSupervisado { get; set; } = "Soplador (Blower) y Difusores";

    public bool FlujoAireContinuo { get; set; } = true;

    /// <summary>Indica si esta incidencia destaca en rojo el estanque afectado en el panel general .</summary>
    public bool DestacarAlertaRojaEnPanel { get; set; } = false;

    /// <summary>Observación detallada de baja presión o falla mecánica cuando se reporta anomalía .</summary>
    [MaxLength(500)]
    public string? ObservacionIncidencia { get; set; }

    [Required]
    public int UsuarioResponsableId { get; set; }
    public virtual Usuario UsuarioResponsable { get; set; } = null!;

}
