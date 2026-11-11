using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar la siembra controlada de un lote de alevines (HU-02).
/// </summary>
public class CrearSiembraDto
{
    /// <summary>Identificador del estanque (EST-01 a EST-05) que debe estar en estado 'Disponible'.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar un estanque válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser mayor a 0.")]
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    /// <summary>Fecha y hora de inicio de la siembra.</summary>
    /// <example>2026-11-11T08:00:00</example>
    [Required(ErrorMessage = "La fecha de inicio de la siembra es obligatoria.")]
    [JsonPropertyName("fechaInicio")]
    public DateTime FechaInicio { get; set; } = DateTime.Now;

    /// <summary>Cantidad de alevines a sembrar. Estándar: 3,000. Capacidad máxima: 10,000.</summary>
    /// <example>3000</example>
    [Required(ErrorMessage = "La cantidad de alevines a sembrar es obligatoria.")]
    [Range(1, 10000, ErrorMessage = "La cantidad sembrada debe estar entre 1 y 10,000 alevines.")]
    [JsonPropertyName("cantidadSembrada")]
    public int CantidadSembrada { get; set; } = 3000;

    /// <summary>Costo unitario por alevín entre RD$5.00 y RD$8.00 (RN-03).</summary>
    /// <example>6.00</example>
    [Required(ErrorMessage = "El costo unitario por alevín es obligatorio.")]
    [Range(5.00, 8.00, ErrorMessage = "El costo unitario por alevín debe estar estrictamente entre RD$5.00 y RD$8.00.")]
    [JsonPropertyName("costoUnitario")]
    public decimal CostoUnitario { get; set; } = 6.00m;

    /// <summary>Verificación previa obligatoria: confirma que el estanque tiene nivel de agua adecuado (RN-02 / Escenario 3).</summary>
    /// <example>true</example>
    [Required(ErrorMessage = "Debe confirmar la verificación previa de llenado de agua.")]
    [JsonPropertyName("verificacionLlenadoAgua")]
    public bool VerificacionLlenadoAgua { get; set; }

    /// <summary>Verificación previa obligatoria: confirma el flujo continuo de aire y blower activo (RN-02 / Escenario 3).</summary>
    /// <example>true</example>
    [Required(ErrorMessage = "Debe confirmar la verificación previa de oxigenación.")]
    [JsonPropertyName("verificacionOxigenacion")]
    public bool VerificacionOxigenacion { get; set; }

    /// <summary>Confirmación obligatoria si la cantidad es superior a 3,000 alevines (RN-01 / Escenario 2).</summary>
    /// <example>false</example>
    [JsonPropertyName("confirmarAlertaDensidad")]
    public bool ConfirmarAlertaDensidad { get; set; } = false;

    /// <summary>Identificador del trabajador / Encargado de Crianza que realiza la siembra.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;

    /// <summary>Observaciones adicionales u origen del lote.</summary>
    /// <example>Alevines de Tilapia Roja de excelente vitalidad y talla homogénea.</example>
    [MaxLength(500, ErrorMessage = "Las observaciones no pueden superar los 500 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }
}

/// <summary>
/// DTO para actualización de datos operativos o estado del lote.
/// </summary>
public class ActualizarSiembraDto
{
    [Required(ErrorMessage = "El identificador del lote es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del lote debe ser mayor a 0.")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [Range(0, 10000, ErrorMessage = "La población actual no puede ser negativa ni superar los 10,000 alevines.")]
    [JsonPropertyName("poblacionActual")]
    public int? PoblacionActual { get; set; }

    [MaxLength(40, ErrorMessage = "El estado no puede superar los 40 caracteres.")]
    [JsonPropertyName("estadoLote")]
    public string? EstadoLote { get; set; }

    [MaxLength(500, ErrorMessage = "Las observaciones no pueden superar los 500 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }
}

/// <summary>
/// DTO de respuesta detallada de la siembra (HU-02) sin exponer entidades internas ni propiedades de navegación de EF Core.
/// </summary>
public class SiembraDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("especie")]
    public string Especie { get; set; } = "Tilapia Roja";

    [JsonPropertyName("fechaSiembra")]
    public DateTime FechaSiembra { get; set; }

    [JsonPropertyName("fechaEstimadaCosecha")]
    public DateTime FechaEstimadaCosecha { get; set; }

    [JsonPropertyName("cantidadSembrada")]
    public int CantidadSembrada { get; set; }

    [JsonPropertyName("poblacionActual")]
    public int PoblacionActual { get; set; }

    [JsonPropertyName("costoUnitarioAlevin")]
    public decimal CostoUnitarioAlevin { get; set; }

    [JsonPropertyName("costoTotalInicial")]
    public decimal CostoTotalInicial { get; set; }

    [JsonPropertyName("verificacionLlenadoAgua")]
    public bool VerificacionLlenadoAgua { get; set; }

    [JsonPropertyName("verificacionOxigenacion")]
    public bool VerificacionOxigenacion { get; set; }

    [JsonPropertyName("confirmacionAlertaDensidad")]
    public bool ConfirmacionAlertaDensidad { get; set; }

    [JsonPropertyName("estadoLote")]
    public string EstadoLote { get; set; } = string.Empty;

    [JsonPropertyName("diasTranscurridos")]
    public int DiasTranscurridos { get; set; }

    [JsonPropertyName("nombreResponsable")]
    public string NombreResponsable { get; set; } = string.Empty;
}

