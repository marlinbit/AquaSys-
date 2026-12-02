using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO con el detalle de existencias en tiempo real (en quintales y libras) y estado de alerta preventiva de un insumo (HU-10 / RN-05).
/// </summary>
public class EstadoExistenciaInsumoDto
{
    [JsonPropertyName("insumoId")]
    public int InsumoId { get; set; }

    [JsonPropertyName("codigo")]
    public string Codigo { get; set; } = string.Empty;

    [JsonPropertyName("nombreProducto")]
    public string NombreProducto { get; set; } = string.Empty;

    [JsonPropertyName("categoria")]
    public string Categoria { get; set; } = string.Empty;

    [JsonPropertyName("etapaAlimento")]
    public string? EtapaAlimento { get; set; }

    // Existencias simultáneas en libras y quintales (Escenario 1)
    [JsonPropertyName("stockActualLibras")]
    public decimal StockActualLibras { get; set; }

    [JsonPropertyName("stockActualQuintales")]
    public decimal StockActualQuintales { get; set; }

    // Umbrales mínimos configurados (Escenario 2 y 3)
    [JsonPropertyName("umbralMinimoLibras")]
    public decimal UmbralMinimoLibras { get; set; }

    [JsonPropertyName("umbralMinimoQuintales")]
    public decimal UmbralMinimoQuintales { get; set; }

    // Indicadores de alerta preventiva
    [JsonPropertyName("alertaStockCriticoActiva")]
    public bool AlertaStockCriticoActiva { get; set; }

    /// <summary>Nivel de alerta: 'Agotado', 'Stock Crítico', 'Alerta Preventiva' o 'Óptimo'.</summary>
    [JsonPropertyName("nivelAlerta")]
    public string NivelAlerta { get; set; } = "Óptimo";

    [JsonPropertyName("porcentajeRespectoUmbral")]
    public decimal PorcentajeRespectoUmbral { get; set; }

    // Sugerencia de reabastecimiento y valorización
    [JsonPropertyName("quintalesFaltantesParaUmbral")]
    public decimal QuintalesFaltantesParaUmbral { get; set; }

    [JsonPropertyName("costoReferenciaQuintalRD")]
    public decimal CostoReferenciaQuintalRD { get; set; }

    [JsonPropertyName("valorizacionInventarioActualRD")]
    public decimal ValorizacionInventarioActualRD { get; set; }

    [JsonPropertyName("costoEstimadoReposicionMinimaRD")]
    public decimal CostoEstimadoReposicionMinimaRD { get; set; }

    [JsonPropertyName("mensajeRecomendacion")]
    public string MensajeRecomendacion { get; set; } = string.Empty;

    [JsonPropertyName("fechaUltimaActualizacion")]
    public DateTime? FechaUltimaActualizacion { get; set; }
}

/// <summary>
/// Panel gerencial consolidado de existencias y alertas preventivas del almacén (HU-10).
/// </summary>
public class PanelMonitoreoAlmacenDto
{
    [JsonPropertyName("fechaConsulta")]
    public DateTime FechaConsulta { get; set; } = DateTime.Now;

    [JsonPropertyName("totalInsumosMonitoreados")]
    public int TotalInsumosMonitoreados { get; set; }

    [JsonPropertyName("insumosAgotados")]
    public int InsumosAgotados { get; set; }

    [JsonPropertyName("insumosEnStockCritico")]
    public int InsumosEnStockCritico { get; set; }

    [JsonPropertyName("insumosEnAlertaPreventiva")]
    public int InsumosEnAlertaPreventiva { get; set; }

    [JsonPropertyName("insumosEnEstadoOptimo")]
    public int InsumosEnEstadoOptimo { get; set; }

    [JsonPropertyName("valorizacionTotalAlmacenRD")]
    public decimal ValorizacionTotalAlmacenRD { get; set; }

    [JsonPropertyName("inversionEstimadaReposicionRD")]
    public decimal InversionEstimadaReposicionRD { get; set; }

    [JsonPropertyName("alertasActivas")]
    public List<EstadoExistenciaInsumoDto> AlertasActivas { get; set; } = new();

    [JsonPropertyName("existencias")]
    public List<EstadoExistenciaInsumoDto> Existencias { get; set; } = new();
}

/// <summary>
/// DTO de entrada para reconfigurar el umbral mínimo preventivo de un insumo en almacén (HU-10, Escenario 3).
/// Exclusivo para Propietario / Administrador.
/// </summary>
public class ConfigurarUmbralMinimoDto
{
    /// <summary>Identificador del insumo en el catálogo de almacén.</summary>
    /// <example>3</example>
    [Required(ErrorMessage = "Debe seleccionar el insumo a configurar.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del insumo debe ser mayor a cero.")]
    [JsonPropertyName("insumoId")]
    public int InsumoId { get; set; }

    /// <summary>Nuevo umbral mínimo preventivo expresado en quintales (1 qq = 100 lb).</summary>
    /// <example>5.00</example>
    [Required(ErrorMessage = "Debe indicar el nuevo umbral mínimo en quintales.")]
    [Range(0.01, 1000.00, ErrorMessage = "El umbral mínimo debe ser mayor a 0 y menor o igual a 1,000 quintales.")]
    [JsonPropertyName("umbralMinimoQuintales")]
    public decimal UmbralMinimoQuintales { get; set; }

    /// <summary>Identificador del usuario Propietario / Administrador que autoriza el cambio.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe indicar el usuario Propietario / Administrador.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del usuario debe ser mayor a cero.")]
    [JsonPropertyName("usuarioPropietarioId")]
    public int UsuarioPropietarioId { get; set; } = 1;
}
