using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar una aplicación sanitaria o desparasitante disuelto en el agua (HU-06, RN-06).
/// Requiere la identificación del estanque, el insumo sanitario, el tipo de anomalía y el síntoma observado.
/// </summary>
public class RegistrarAplicacionSanitariaDto
{
    /// <summary>Identificador del estanque afectado.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar obligatoriamente el estanque afectado.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser un número entero mayor a cero.")]
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    /// <summary>Identificador del lote en cría. Si no se especifica, se vincula automáticamente al lote activo del estanque.</summary>
    /// <example>1</example>
    [JsonPropertyName("loteId")]
    public int? LoteId { get; set; }

    /// <summary>Identificador del insumo sanitario o desparasitante del almacén.</summary>
    /// <example>4</example>
    [Required(ErrorMessage = "Debe seleccionar obligatoriamente el insumo sanitario o desparasitante a aplicar.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del insumo debe ser mayor a cero.")]
    [JsonPropertyName("insumoSanitarioId")]
    public int InsumoSanitarioId { get; set; }

    /// <summary>Fecha y hora de la aplicación del tratamiento.</summary>
    /// <example>2026-11-17T09:30:00</example>
    [Required(ErrorMessage = "La fecha y hora de la aplicación es obligatoria.")]
    [JsonPropertyName("fechaHoraAplicacion")]
    public DateTime FechaHoraAplicacion { get; set; } = DateTime.Now;

    /// <summary>Tipo de hallazgo en la inspección visual: 'Signos de estrés', 'Anomalía viral', 'Anomalía bacteriana' o 'Parasitaria / Hongos'.</summary>
    /// <example>Signos de estrés</example>
    [Required(ErrorMessage = "Debe indicar el tipo de anomalía detectada en la inspección visual.")]
    [MaxLength(80, ErrorMessage = "El tipo de anomalía no puede superar 80 caracteres.")]
    [JsonPropertyName("tipoAnomaliaDetectada")]
    public string TipoAnomaliaDetectada { get; set; } = "Signos de estrés";

    /// <summary>Descripción detallada y obligatoria del síntoma observado en los peces (HU-06 Escenario 2).</summary>
    /// <example>Nado lento en superficie y respiración acelerada.</example>
    [Required(ErrorMessage = "Debe describir obligatoriamente el síntoma observado en los peces.")]
    [MinLength(5, ErrorMessage = "El síntoma observado debe tener al menos 5 caracteres.")]
    [MaxLength(500, ErrorMessage = "La descripción del síntoma no puede superar 500 caracteres.")]
    [JsonPropertyName("sintomaObservado")]
    public string SintomaObservado { get; set; } = string.Empty;

    /// <summary>Dosis aplicada al agua en libras.</summary>
    /// <example>5.00</example>
    [Required(ErrorMessage = "Debe indicar la dosis aplicada.")]
    [Range(0.01, 1000.00, ErrorMessage = "La dosis aplicada debe ser mayor a 0 y menor a 1,000 libras.")]
    [JsonPropertyName("dosisAplicada")]
    public decimal DosisAplicada { get; set; }

    /// <summary>Unidad de medida (por defecto 'Libras').</summary>
    /// <example>Libras</example>
    [MaxLength(30)]
    [JsonPropertyName("unidadMedida")]
    public string UnidadMedida { get; set; } = "Libras";

    /// <summary>Método de aplicación utilizado.</summary>
    /// <example>Disuelto directamente en el agua del estanque</example>
    [MaxLength(100)]
    [JsonPropertyName("metodoAplicacion")]
    public string MetodoAplicacion { get; set; } = "Disuelto directamente en el agua del estanque";

    /// <summary>Observaciones adicionales sobre el tratamiento o condiciones del agua.</summary>
    /// <example>Tratamiento preventivo matutino tras lluvias intensas.</example>
    [MaxLength(300, ErrorMessage = "Las observaciones no pueden superar 300 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    /// <summary>Identificador del operario / Encargado de Crianza que administra el tratamiento.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;
}

/// <summary>
/// DTO con el detalle completo de la aplicación sanitaria registrada y el costo imputado al lote (HU-06).
/// </summary>
public class AplicacionSanitariaDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("fechaHoraAplicacion")]
    public DateTime FechaHoraAplicacion { get; set; }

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

    [JsonPropertyName("insumoSanitarioId")]
    public int InsumoSanitarioId { get; set; }

    [JsonPropertyName("codigoInsumo")]
    public string CodigoInsumo { get; set; } = string.Empty;

    [JsonPropertyName("nombreInsumo")]
    public string NombreInsumo { get; set; } = string.Empty;

    [JsonPropertyName("tipoAnomaliaDetectada")]
    public string TipoAnomaliaDetectada { get; set; } = string.Empty;

    [JsonPropertyName("sintomaObservado")]
    public string SintomaObservado { get; set; } = string.Empty;

    [JsonPropertyName("dosisAplicada")]
    public decimal DosisAplicada { get; set; }

    [JsonPropertyName("unidadMedida")]
    public string UnidadMedida { get; set; } = "Libras";

    [JsonPropertyName("metodoAplicacion")]
    public string MetodoAplicacion { get; set; } = string.Empty;

    [JsonPropertyName("costoTratamientoImputado")]
    public decimal CostoTratamientoImputado { get; set; }

    [JsonPropertyName("stockRestanteInsumoLibras")]
    public decimal StockRestanteInsumoLibras { get; set; }

    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [JsonPropertyName("nombreOperario")]
    public string NombreOperario { get; set; } = string.Empty;
}

/// <summary>
/// DTO con el historial sanitario consolidado de un lote para la ficha técnica previa a la cosecha (HU-06 Escenario 3).
/// </summary>
public class ResumenSanitarioLoteDto
{
    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("totalTratamientosRecibidos")]
    public int TotalTratamientosRecibidos { get; set; }

    [JsonPropertyName("costoTotalSanitarioRD")]
    public decimal CostoTotalSanitarioRD { get; set; }

    [JsonPropertyName("tratamientos")]
    public List<AplicacionSanitariaDetalleDto> Tratamientos { get; set; } = new();
}

/// <summary>
/// DTO informativo de insumo sanitario disponible en bodega para selección ágil en la aplicación.
/// </summary>
public class InsumoSanitarioDisponibleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("codigo")]
    public string Codigo { get; set; } = string.Empty;

    [JsonPropertyName("nombreProducto")]
    public string NombreProducto { get; set; } = string.Empty;

    [JsonPropertyName("stockActualLibras")]
    public decimal StockActualLibras { get; set; }

    [JsonPropertyName("costoPromedioPorLibra")]
    public decimal CostoPromedioPorLibra { get; set; }
}
