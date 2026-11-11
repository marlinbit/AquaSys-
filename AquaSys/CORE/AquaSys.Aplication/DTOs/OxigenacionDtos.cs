using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class RegistrarChequeoOxigenacionDto
{
    [Required(ErrorMessage = "Debe seleccionar el estanque que fue supervisado.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un estanque válido.")]
    public int? EstanqueId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar el estado operativo ('Óptimo / Flujo continuo' o 'Alerta / Anomalía').")]
    public string EstadoOperativo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar el equipo supervisado ('Soplador (Blower)', 'Aireador / Paleta de difusión' o 'Flujo general').")]
    public string EquipoSupervisado { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "La observación no puede superar los 500 caracteres.")]
    public string? Observacion { get; set; }

    public int UsuarioId { get; set; }
}

public class FiltroHistorialOxigenacionDto
{
    public int? EstanqueId { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class EstanqueOxigenacionDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public bool AlertaActiva { get; set; }
    public DateTime? UltimoChequeo { get; set; }
    public string? UltimaObservacion { get; set; }
}

public class ChequeoOxigenacionListadoDto
{
    public int Id { get; set; }
    public DateTime FechaHoraChequeo { get; set; }
    public string CodigoEstanque { get; set; } = string.Empty;
    public string NombreEstanque { get; set; } = string.Empty;
    public string EstadoOperativo { get; set; } = string.Empty;
    public string EquipoSupervisado { get; set; } = string.Empty;
    public bool FlujoAireContinuo { get; set; }
    public bool DestacarAlertaRoja { get; set; }
    public string? Observacion { get; set; }
    public string NombreResponsable { get; set; } = string.Empty;
}
