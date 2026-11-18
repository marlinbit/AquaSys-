using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO con la guía completa de dosificación sugerida para el lote activo de un estanque (HU-04, RN-04).
/// Cubre las transiciones de la semana 1 (0.75 lb), semana 2 (1.50 lb), día 22 (5.00 lb) y mes 2+ (20 a 25 lb).
/// </summary>
public class GuiaDosificacionEstanqueDto
{
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("estadoEstanque")]
    public string EstadoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("loteId")]
    public int? LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string? CodigoLote { get; set; }

    [JsonPropertyName("fechaSiembra")]
    public DateTime? FechaSiembra { get; set; }

    [JsonPropertyName("diasEdadLote")]
    public int DiasEdadLote { get; set; }

    [JsonPropertyName("poblacionActualEstimada")]
    public int PoblacionActualEstimada { get; set; }

    /// <summary>Nombre de la etapa técnica actual según la edad del lote (RN-04).</summary>
    [JsonPropertyName("etapaActual")]
    public string EtapaActual { get; set; } = string.Empty;

    /// <summary>Tipo de alimento requerido: 'Iniciador', 'Crecimiento' o 'Engorde'.</summary>
    [JsonPropertyName("tipoAlimentoRequerido")]
    public string TipoAlimentoRequerido { get; set; } = string.Empty;

    [JsonPropertyName("insumoAlimentoId")]
    public int? InsumoAlimentoId { get; set; }

    [JsonPropertyName("nombreInsumoAlimento")]
    public string? NombreInsumoAlimento { get; set; }

    /// <summary>Ración recomendada por toma en libras.</summary>
    [JsonPropertyName("racionSugeridaLibras")]
    public decimal RacionSugeridaLibras { get; set; }

    [JsonPropertyName("racionMinimaLibras")]
    public decimal RacionMinimaLibras { get; set; }

    [JsonPropertyName("racionMaximaLibras")]
    public decimal RacionMaximaLibras { get; set; }

    /// <summary>Frecuencia de alimentación recomendada (estándar: cada 2 horas).</summary>
    [JsonPropertyName("frecuenciaHoras")]
    public int FrecuenciaHoras { get; set; } = 2;

    /// <summary>Horarios sugeridos durante la jornada diurna.</summary>
    [JsonPropertyName("horariosSugeridos")]
    public List<string> HorariosSugeridos { get; set; } = new()
    {
        "06:00", "08:00", "10:00", "12:00", "14:00", "16:00", "18:00"
    };

    [JsonPropertyName("tomasPorDia")]
    public int TomasPorDia { get; set; } = 7;

    /// <summary>Consumo total proyectado para el estanque en el día de hoy en libras.</summary>
    [JsonPropertyName("consumoDiarioProyectadoLibras")]
    public decimal ConsumoDiarioProyectadoLibras { get; set; }

    /// <summary>Indica si en esta etapa se utiliza la medida dosificadora (vasito) en lugar de báscula (Etapa inicial).</summary>
    [JsonPropertyName("aplicaMedidaVasito")]
    public bool AplicaMedidaVasito { get; set; }

    [JsonPropertyName("equivalenteVasitoLibras")]
    public decimal EquivalenteVasitoLibras { get; set; }

    /// <summary>Número aproximado de medidas (vasitos) por toma si aplicaMedidaVasito = true.</summary>
    [JsonPropertyName("numeroVasitosSugeridos")]
    public decimal? NumeroVasitosSugeridos { get; set; }

    /// <summary>Instrucción operativa para el Encargado de Crianza.</summary>
    [JsonPropertyName("indicacionOperativa")]
    public string IndicacionOperativa { get; set; } = string.Empty;

    /// <summary>Indica si hoy ocurre un hito de cambio de pauta (Día 8, Día 15, Día 22 o Día 60).</summary>
    [JsonPropertyName("esDiaDeCambioPauta")]
    public bool EsDiaDeCambioPauta { get; set; }

    /// <summary>Notificación o alerta destacada si hoy corresponde un cambio de dieta nutricional (Escenario 2 y 3).</summary>
    [JsonPropertyName("notificacionCambioEtapa")]
    public string? NotificacionCambioEtapa { get; set; }

    /// <summary>Días restantes para el próximo cambio de etapa nutricional.</summary>
    [JsonPropertyName("diasParaSiguienteCambioEtapa")]
    public int DiasParaSiguienteCambioEtapa { get; set; }

    // Disponibilidad en bodega
    [JsonPropertyName("stockDisponibleLibras")]
    public decimal StockDisponibleLibras { get; set; }

    [JsonPropertyName("stockDisponibleQuintales")]
    public decimal StockDisponibleQuintales { get; set; }

    [JsonPropertyName("tieneStockSuficiente")]
    public bool TieneStockSuficiente { get; set; }

    [JsonPropertyName("alertaStockInsuficiente")]
    public string? AlertaStockInsuficiente { get; set; }
}

/// <summary>
/// DTO con el catálogo de pautas parametrizadas de la granja (HU-04).
/// </summary>
public class PautaDosificacionCatalogoDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("codigoPauta")]
    public string CodigoPauta { get; set; } = string.Empty;

    [JsonPropertyName("nombreEtapa")]
    public string NombreEtapa { get; set; } = string.Empty;

    [JsonPropertyName("tipoAlimentoRequerido")]
    public string TipoAlimentoRequerido { get; set; } = string.Empty;

    [JsonPropertyName("diaInicioCiclo")]
    public int DiaInicioCiclo { get; set; }

    [JsonPropertyName("diaFinCiclo")]
    public int DiaFinCiclo { get; set; }

    [JsonPropertyName("frecuenciaHoras")]
    public int FrecuenciaHoras { get; set; }

    [JsonPropertyName("racionMinimaLibras")]
    public decimal RacionMinimaLibras { get; set; }

    [JsonPropertyName("racionMaximaLibras")]
    public decimal RacionMaximaLibras { get; set; }

    [JsonPropertyName("consumoMensualAproximadoLibras")]
    public decimal? ConsumoMensualAproximadoLibras { get; set; }

    [JsonPropertyName("aplicaMedidaVasito")]
    public bool AplicaMedidaVasito { get; set; }

    [JsonPropertyName("indicacionOperativa")]
    public string IndicacionOperativa { get; set; } = string.Empty;

    [JsonPropertyName("activa")]
    public bool Activa { get; set; }
}

/// <summary>
/// DTO de entrada para simular o calcular la pauta de alimentación según la edad en días o fecha de siembra.
/// </summary>
public class SimularPautaDosificacionDto
{
    /// <summary>Días de edad transcurridos desde la siembra (1 a 210).</summary>
    /// <example>22</example>
    [Range(1, 250, ErrorMessage = "Los días de edad deben estar entre 1 y 250.")]
    [JsonPropertyName("diasEdad")]
    public int? DiasEdad { get; set; }

    /// <summary>Opcional: Fecha de siembra si no se indican los días directamente.</summary>
    /// <example>2026-10-26</example>
    [JsonPropertyName("fechaSiembra")]
    public DateTime? FechaSiembra { get; set; }

    /// <summary>Cantidad de alevines (por defecto 3,000).</summary>
    /// <example>3000</example>
    [Range(1, 10000, ErrorMessage = "La cantidad de alevines debe estar entre 1 y 10,000.")]
    [JsonPropertyName("cantidadAlevines")]
    public int CantidadAlevines { get; set; } = 3000;
}

/// <summary>
/// DTO de salida con el cálculo simulado de la pauta.
/// </summary>
public class SimulacionDosificacionDto
{
    [JsonPropertyName("diasEdadCalculados")]
    public int DiasEdadCalculados { get; set; }

    [JsonPropertyName("etapaCalculada")]
    public string EtapaCalculada { get; set; } = string.Empty;

    [JsonPropertyName("tipoAlimentoRequerido")]
    public string TipoAlimentoRequerido { get; set; } = string.Empty;

    [JsonPropertyName("racionSugeridaLibras")]
    public decimal RacionSugeridaLibras { get; set; }

    [JsonPropertyName("frecuenciaHoras")]
    public int FrecuenciaHoras { get; set; } = 2;

    [JsonPropertyName("aplicaMedidaVasito")]
    public bool AplicaMedidaVasito { get; set; }

    [JsonPropertyName("indicacionOperativa")]
    public string IndicacionOperativa { get; set; } = string.Empty;

    [JsonPropertyName("consumoDiarioEstimadoLibras")]
    public decimal ConsumoDiarioEstimadoLibras { get; set; }

    [JsonPropertyName("notificacionCambioEtapa")]
    public string? NotificacionCambioEtapa { get; set; }
}
