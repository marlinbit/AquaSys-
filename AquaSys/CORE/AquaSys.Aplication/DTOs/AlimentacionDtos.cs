using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar una ración diaria de alimentación (HU-03).
/// Permite el registro directo en libras o mediante el número de medidas dosificadoras (vasito) en la etapa inicial.
/// </summary>
public class RegistrarRacionDto
{
    /// <summary>Identificador del estanque en cría.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar un estanque válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser mayor a 0.")]
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    /// <summary>Identificador opcional del lote. Si no se indica, se asocia automáticamente al lote activo en cría del estanque.</summary>
    /// <example>1</example>
    [JsonPropertyName("loteId")]
    public int? LoteId { get; set; }

    /// <summary>Identificador del alimento en almacén (Iniciador, Crecimiento o Engorde).</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar un insumo de alimento balanceado válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del insumo debe ser mayor a 0.")]
    [JsonPropertyName("insumoAlimentoId")]
    public int InsumoAlimentoId { get; set; }

    /// <summary>Fecha de la alimentación.</summary>
    /// <example>2026-11-17T08:00:00</example>
    [Required(ErrorMessage = "La fecha de alimentación es obligatoria.")]
    [JsonPropertyName("fechaAlimentacion")]
    public DateTime FechaAlimentacion { get; set; } = DateTime.Now;

    /// <summary>Horario o toma del día (formato HH:mm o HH:mm:ss, cada 2 horas).</summary>
    /// <example>08:00:00</example>
    [Required(ErrorMessage = "Debe indicar el horario de la toma.")]
    [JsonPropertyName("horarioToma")]
    public string HorarioToma { get; set; } = DateTime.Now.ToString("HH:mm:ss");

    /// <summary>Indica si la toma fue medida usando el vasito dosificador en la etapa inicial.</summary>
    /// <example>false</example>
    [JsonPropertyName("usaMedidaVasito")]
    public bool UsaMedidaVasito { get; set; } = false;

    /// <summary>Número de vasitos suministrados (requerido si usaMedidaVasito = true).</summary>
    /// <example>10.00</example>
    [JsonPropertyName("numeroMedidasVasito")]
    public decimal? NumeroMedidasVasito { get; set; }

    /// <summary>Cantidad de libras suministradas (requerido si usaMedidaVasito = false; o calculado automáticamente si se usa vasito).</summary>
    /// <example>0.75</example>
    [JsonPropertyName("cantidadLibras")]
    public decimal? CantidadLibras { get; set; }

    /// <summary>Observaciones adicionales sobre la toma o comportamiento de los peces.</summary>
    /// <example>Consumo voraz en superficie, excelente respuesta.</example>
    [MaxLength(300, ErrorMessage = "Las observaciones no pueden superar 300 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    /// <summary>Confirmación requerida si se desea registrar una toma adicional en el mismo horario o ventana cercana.</summary>
    /// <example>false</example>
    [JsonPropertyName("confirmarTomaAdicional")]
    public bool ConfirmarTomaAdicional { get; set; } = false;

    /// <summary>Identificador del operario / Encargado de Crianza que administra la dosis.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;
}

/// <summary>
/// DTO de entrada para modificar o corregir una ración de alimentación previamente registrada (HU-03).
/// Ajusta automáticamente la diferencia en el inventario del almacén y en el consumo acumulado del lote.
/// </summary>
public class ActualizarRacionDto
{
    /// <summary>Identificador de la ración a modificar.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "El identificador de la ración es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador de la ración debe ser mayor a 0.")]
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>Identificador del insumo de alimento balanceado.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar un insumo de alimento balanceado válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del insumo debe ser mayor a 0.")]
    [JsonPropertyName("insumoAlimentoId")]
    public int InsumoAlimentoId { get; set; }

    /// <summary>Fecha corregida de la alimentación.</summary>
    /// <example>2026-11-17T08:00:00</example>
    [Required(ErrorMessage = "La fecha de alimentación es obligatoria.")]
    [JsonPropertyName("fechaAlimentacion")]
    public DateTime FechaAlimentacion { get; set; } = DateTime.Now;

    /// <summary>Horario corregido de la toma (formato HH:mm o HH:mm:ss).</summary>
    /// <example>08:00:00</example>
    [Required(ErrorMessage = "Debe indicar el horario de la toma.")]
    [JsonPropertyName("horarioToma")]
    public string HorarioToma { get; set; } = string.Empty;

    /// <summary>Indica si se utilizó la medida en vasitos.</summary>
    /// <example>false</example>
    [JsonPropertyName("usaMedidaVasito")]
    public bool UsaMedidaVasito { get; set; } = false;

    /// <summary>Número de medidas (vasitos) si aplica.</summary>
    /// <example>10.00</example>
    [JsonPropertyName("numeroMedidasVasito")]
    public decimal? NumeroMedidasVasito { get; set; }

    /// <summary>Cantidad de libras si no se utilizó vasito.</summary>
    /// <example>1.50</example>
    [JsonPropertyName("cantidadLibras")]
    public decimal? CantidadLibras { get; set; }

    /// <summary>Observaciones sobre la corrección.</summary>
    /// <example>Corrección por digitación errónea de horario.</example>
    [MaxLength(300, ErrorMessage = "Las observaciones no pueden superar 300 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    /// <summary>Identificador del operario o administrador que realiza la corrección.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;
}

/// <summary>
/// DTO con el detalle completo de la ración de alimentación registrada y el descuento en bodega (HU-03).
/// </summary>
public class RacionDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("fechaAlimentacion")]
    public DateTime FechaAlimentacion { get; set; }

    [JsonPropertyName("horarioToma")]
    public string HorarioToma { get; set; } = string.Empty;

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

    [JsonPropertyName("diasEdadLote")]
    public int DiasEdadLote { get; set; }

    [JsonPropertyName("etapaAlimentacion")]
    public string EtapaAlimentacion { get; set; } = string.Empty;

    [JsonPropertyName("insumoAlimentoId")]
    public int InsumoAlimentoId { get; set; }

    [JsonPropertyName("codigoInsumo")]
    public string CodigoInsumo { get; set; } = string.Empty;

    [JsonPropertyName("nombreAlimento")]
    public string NombreAlimento { get; set; } = string.Empty;

    [JsonPropertyName("usaMedidaVasito")]
    public bool UsaMedidaVasito { get; set; }

    [JsonPropertyName("numeroMedidasVasito")]
    public decimal? NumeroMedidasVasito { get; set; }

    [JsonPropertyName("equivalenteVasitoLibrasAplicado")]
    public decimal? EquivalenteVasitoLibrasAplicado { get; set; }

    [JsonPropertyName("racionSugeridaLibras")]
    public decimal? RacionSugeridaLibras { get; set; }

    [JsonPropertyName("cantidadLibrasServidas")]
    public decimal CantidadLibrasServidas { get; set; }

    [JsonPropertyName("costoRacionImputado")]
    public decimal CostoRacionImputado { get; set; }

    [JsonPropertyName("stockRestanteAlmacenLibras")]
    public decimal StockRestanteAlmacenLibras { get; set; }

    [JsonPropertyName("stockRestanteAlmacenQuintales")]
    public decimal StockRestanteAlmacenQuintales { get; set; }

    [JsonPropertyName("alertaStockCriticoActiva")]
    public bool AlertaStockCriticoActiva { get; set; }

    [JsonPropertyName("consumoAcumuladoLoteLibras")]
    public decimal ConsumoAcumuladoLoteLibras { get; set; }

    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [JsonPropertyName("nombreOperario")]
    public string NombreOperario { get; set; } = string.Empty;
}

/// <summary>
/// DTO con el resumen de consumo acumulado de alimento por estanque y lote (diario, mensual y total) (HU-03).
/// </summary>
public class ConsumoAcumuladoEstanqueDto
{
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

    [JsonPropertyName("fechaSiembra")]
    public DateTime FechaSiembra { get; set; }

    [JsonPropertyName("diasEdadLote")]
    public int DiasEdadLote { get; set; }

    [JsonPropertyName("etapaActual")]
    public string EtapaActual { get; set; } = string.Empty;

    [JsonPropertyName("pautaRecomendada")]
    public string PautaRecomendada { get; set; } = string.Empty;

    [JsonPropertyName("racionSugeridaLibras")]
    public decimal RacionSugeridaLibras { get; set; }

    [JsonPropertyName("consumoHoyLibras")]
    public decimal ConsumoHoyLibras { get; set; }

    [JsonPropertyName("consumoMesActualLibras")]
    public decimal ConsumoMesActualLibras { get; set; }

    [JsonPropertyName("consumoTotalLoteLibras")]
    public decimal ConsumoTotalLoteLibras { get; set; }

    [JsonPropertyName("costoTotalAlimentoLoteRD")]
    public decimal CostoTotalAlimentoLoteRD { get; set; }

    [JsonPropertyName("totalTomasRegistradas")]
    public int TotalTomasRegistradas { get; set; }
}

/// <summary>
/// DTO con la recomendación técnica de dosificación escalonada según la edad del lote (RN-04).
/// </summary>
public class PautaSugeridaDto
{
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("diasEdadLote")]
    public int DiasEdadLote { get; set; }

    [JsonPropertyName("etapaAlimentacion")]
    public string EtapaAlimentacion { get; set; } = string.Empty;

    [JsonPropertyName("tipoAlimentoRequerido")]
    public string TipoAlimentoRequerido { get; set; } = string.Empty;

    [JsonPropertyName("insumoSugeridoId")]
    public int? InsumoSugeridoId { get; set; }

    [JsonPropertyName("nombreInsumoSugerido")]
    public string? NombreInsumoSugerido { get; set; }

    [JsonPropertyName("racionMinimaLibras")]
    public decimal RacionMinimaLibras { get; set; }

    [JsonPropertyName("racionMaximaLibras")]
    public decimal RacionMaximaLibras { get; set; }

    [JsonPropertyName("racionRecomendadaLibras")]
    public decimal RacionRecomendadaLibras { get; set; }

    [JsonPropertyName("aplicaMedidaVasito")]
    public bool AplicaMedidaVasito { get; set; }

    [JsonPropertyName("equivalenteVasitoLibras")]
    public decimal EquivalenteVasitoLibras { get; set; }

    [JsonPropertyName("frecuenciaHoras")]
    public int FrecuenciaHoras { get; set; } = 2;

    [JsonPropertyName("indicacionOperativa")]
    public string IndicacionOperativa { get; set; } = string.Empty;

    [JsonPropertyName("stockDisponibleAlimentoLibras")]
    public decimal StockDisponibleAlimentoLibras { get; set; }

    [JsonPropertyName("stockDisponibleAlimentoQuintales")]
    public decimal StockDisponibleAlimentoQuintales { get; set; }

    [JsonPropertyName("tieneStockSuficiente")]
    public bool TieneStockSuficiente { get; set; }
}

