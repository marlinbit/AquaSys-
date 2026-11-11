using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class EstanqueResumenDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoMaterial { get; set; } = string.Empty;
    public bool TieneMallaAntipajaros { get; set; }
    public int CapacidadMaximaFisica { get; set; }
    public int DensidadRecomendada { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? MotivoMantenimiento { get; set; }
    public DateTime? FechaUltimoMantenimiento { get; set; }
    public bool AlertaOxigenacionActiva { get; set; }
    public string? CodigoLoteVigente { get; set; }
    public int? PoblacionActual { get; set; }
}

public class CambiarEstadoEstanqueDto
{
    [Required(ErrorMessage = "Debe seleccionar un estanque válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un estanque válido.")]
    public int? EstanqueId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar el nuevo estado del estanque ('Disponible' o 'Mantenimiento').")]
    public string NuevoEstado { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "El motivo de mantenimiento no puede superar los 500 caracteres.")]
    public string? Motivo { get; set; }

    public int UsuarioId { get; set; }
}
