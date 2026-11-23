using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar un pesaje intermedio / muestreo biométrico de un grupo representativo de peces (HU-07, RN-07).
/// </summary>
public class RegistrarMuestreoBiometricoDto
{
    /// <summary>Identificador del estanque en cría (EST-01 a EST-05).</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar obligatoriamente el estanque evaluado.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser un número entero mayor a cero.")]
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    /// <summary>Identificador opcional del lote activo. Si se omite, se vincula automáticamente al lote activo en cría del estanque.</summary>
    /// <example>1</example>
    [JsonPropertyName("loteId")]
    public int? LoteId { get; set; }

    /// <summary>Fecha y hora en que se realiza la toma del pesaje biométrico.</summary>
    /// <example>2026-11-18T09:00:00</example>
    [Required(ErrorMessage = "La fecha del muestreo biométrico es obligatoria.")]
    [JsonPropertyName("fechaMuestreo")]
    public DateTime FechaMuestreo { get; set; } = DateTime.Now;

    /// <summary>Cantidad de peces vivos capturados y pesados en la muestra representativa (ej. 40 ejemplares).</summary>
    /// <example>40</example>
    [Required(ErrorMessage = "Debe indicar la cantidad de peces capturados en la muestra.")]
    [Range(1, 10000, ErrorMessage = "La cantidad de peces en la muestra debe ser mayor a cero y no superar la capacidad instalada.")]
    [JsonPropertyName("numeroPecesMuestra")]
    public int NumeroPecesMuestra { get; set; }

    /// <summary>Peso conjunto total en libras de la muestra representativa (ej. 32.00 lb).</summary>
    /// <example>32.00</example>
    [Required(ErrorMessage = "Debe indicar el peso conjunto total de la muestra en libras.")]
    [Range(0.01, 100000.00, ErrorMessage = "El peso conjunto de la muestra debe ser un valor positivo mayor a cero.")]
    [JsonPropertyName("pesoConjuntoMuestraLibras")]
    public decimal PesoConjuntoMuestraLibras { get; set; }

    /// <summary>Observaciones adicionales sobre la apariencia de los peces, homogeneidad de talla o condiciones del estanque.</summary>
    /// <example>Peces con excelente vitalidad, aletas intactas y coloración homogénea.</example>
    [MaxLength(300, ErrorMessage = "Las observaciones no pueden superar los 300 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    /// <summary>Identificador del operario / Encargado de Crianza que registra el muestreo.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;
}

/// <summary>
/// DTO de respuesta con el detalle completo del muestreo biométrico y su evaluación comercial (HU-07, RN-07).
/// </summary>
public class MuestreoBiometricoDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("fechaMuestreo")]
    public DateTime FechaMuestreo { get; set; }

    [JsonPropertyName("diasEdadLote")]
    public int DiasEdadLote { get; set; }

    [JsonPropertyName("numeroPecesMuestra")]
    public int NumeroPecesMuestra { get; set; }

    [JsonPropertyName("pesoConjuntoMuestraLibras")]
    public decimal PesoConjuntoMuestraLibras { get; set; }

    /// <summary>Peso promedio unitario por pez en libras (calculado: PesoConjunto / NumeroPeces).</summary>
    [JsonPropertyName("pesoPromedioUnitarioLibras")]
    public decimal PesoPromedioUnitarioLibras { get; set; }

    /// <summary>Indica si el peso promedio se ubica entre 0.50 lb y 1.25 lb (Escenario 1).</summary>
    [JsonPropertyName("dentroRangoComercialOptimo")]
    public bool DentroRangoComercialOptimo { get; set; }

    /// <summary>Indica si el promedio es menor a 0.50 lb (alerta de rechazo - Escenario 2).</summary>
    [JsonPropertyName("alertaPesoInsuficiente")]
    public bool AlertaPesoInsuficiente { get; set; }

    /// <summary>Clasificación textual comercial del lote.</summary>
    [JsonPropertyName("clasificacionComercial")]
    public string ClasificacionComercial { get; set; } = string.Empty;

    /// <summary>Mensaje informativo o de advertencia según la evaluación del peso promedio.</summary>
    [JsonPropertyName("mensajeEvaluacion")]
    public string MensajeEvaluacion { get; set; } = string.Empty;

    /// <summary>Evolución: libras ganadas o perdidas respecto al muestreo anterior (Escenario 3).</summary>
    [JsonPropertyName("gananciaPesoRespectoAnteriorLb")]
    public decimal? GananciaPesoRespectoAnteriorLb { get; set; }

    /// <summary>Confirma que los peces fueron devueltos vivos al agua sin descontar población.</summary>
    [JsonPropertyName("pecesDevueltosVivosAlAgua")]
    public bool PecesDevueltosVivosAlAgua { get; set; } = true;

    /// <summary>Población total estimada de peces vivos en el lote, intacta tras el muestreo.</summary>
    [JsonPropertyName("poblacionActualLote")]
    public int PoblacionActualLote { get; set; }

    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [JsonPropertyName("usuarioOperarioId")]
    public int UsuarioOperarioId { get; set; }

    [JsonPropertyName("nombreOperario")]
    public string NombreOperario { get; set; } = string.Empty;

    [JsonPropertyName("fechaRegistro")]
    public DateTime FechaRegistro { get; set; }
}

/// <summary>
/// DTO con la evolución cronológica e histórica de muestreos de un lote/estanque (HU-07 Escenario 3).
/// </summary>
public class HistorialMuestreoLoteDto
{
    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("totalMuestreosRealizados")]
    public int TotalMuestreosRealizados { get; set; }

    [JsonPropertyName("ultimoPesoPromedioLb")]
    public decimal? UltimoPesoPromedioLb { get; set; }

    [JsonPropertyName("gananciaTotalAcumuladaLb")]
    public decimal? GananciaTotalAcumuladaLb { get; set; }

    [JsonPropertyName("dentroRangoComercialOptimo")]
    public bool DentroRangoComercialOptimo { get; set; }

    [JsonPropertyName("clasificacionActual")]
    public string ClasificacionActual { get; set; } = string.Empty;

    [JsonPropertyName("muestreos")]
    public List<MuestreoBiometricoDetalleDto> Muestreos { get; set; } = new();
}

