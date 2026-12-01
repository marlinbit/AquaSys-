using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para generar o recalcular el reporte consolidado de rentabilidad neta y FCA de un lote (HU-13 / RN-09).
/// Acceso exclusivo para Propietario / Administrador.
/// </summary>
public class GenerarReporteRentabilidadDto
{
    /// <summary>Identificador del lote a consolidar.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe indicar el identificador del lote para generar el reporte de rentabilidad.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del lote debe ser un número entero mayor a cero.")]
    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    /// <summary>Identificador del usuario Propietario / Administrador que solicita el reporte.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe indicar el usuario Propietario / Administrador solicitante.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del usuario debe ser mayor a cero.")]
    [JsonPropertyName("usuarioPropietarioId")]
    public int UsuarioPropietarioId { get; set; } = 1;

    /// <summary>Si es true, permite generar un corte preliminar aunque el lote no tenga cosecha final (FCA quedará en 0).</summary>
    /// <example>false</example>
    [JsonPropertyName("permitirCortePreliminarSinCosecha")]
    public bool PermitirCortePreliminarSinCosecha { get; set; } = false;
}

/// <summary>
/// DTO de salida con el detalle financiero y productivo completo de un ciclo/lote (HU-13 / RN-09).
/// </summary>
public class ReporteRentabilidadDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("loteId")]
    public int LoteId { get; set; }

    [JsonPropertyName("codigoLote")]
    public string CodigoLote { get; set; } = string.Empty;

    [JsonPropertyName("estadoLote")]
    public string EstadoLote { get; set; } = string.Empty;

    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    [JsonPropertyName("codigoEstanque")]
    public string CodigoEstanque { get; set; } = string.Empty;

    [JsonPropertyName("nombreEstanque")]
    public string NombreEstanque { get; set; } = string.Empty;

    [JsonPropertyName("fechaSiembra")]
    public DateTime FechaSiembra { get; set; }

    [JsonPropertyName("fechaCierreCiclo")]
    public DateTime? FechaCierreCiclo { get; set; }

    [JsonPropertyName("diasDuracionCiclo")]
    public int DiasDuracionCiclo { get; set; }

    [JsonPropertyName("fechaGeneracion")]
    public DateTime FechaGeneracion { get; set; }

    // Costos acumulados (Escenario 1)
    [JsonPropertyName("costoTotalAlevines")]
    public decimal CostoTotalAlevines { get; set; }

    [JsonPropertyName("costoTotalAlimentoConsumido")]
    public decimal CostoTotalAlimentoConsumido { get; set; }

    [JsonPropertyName("costoTotalInsumosSanitarios")]
    public decimal CostoTotalInsumosSanitarios { get; set; }

    [JsonPropertyName("costoTotalOperativoCiclo")]
    public decimal CostoTotalOperativoCiclo { get; set; }

    // Ingresos y Rentabilidad Neta (Escenario 1)
    [JsonPropertyName("ingresosTotalesPorVentas")]
    public decimal IngresosTotalesPorVentas { get; set; }

    [JsonPropertyName("utilidadNetaRD")]
    public decimal UtilidadNetaRD { get; set; }

    [JsonPropertyName("margenRentabilidadPorcentaje")]
    public decimal MargenRentabilidadPorcentaje { get; set; }

    [JsonPropertyName("retornoInversionROIPorcentaje")]
    public decimal RetornoInversionROIPorcentaje { get; set; }

    [JsonPropertyName("resultadoFinanciero")]
    public string ResultadoFinanciero { get; set; } = string.Empty;

    // Conversión Alimenticia FCA (Escenario 2 / RN-09)
    [JsonPropertyName("totalLibrasAlimentoConsumido")]
    public decimal TotalLibrasAlimentoConsumido { get; set; }

    [JsonPropertyName("totalQuintalesAlimentoConsumido")]
    public decimal TotalQuintalesAlimentoConsumido { get; set; }

    [JsonPropertyName("totalLibrasBiomasaCosechada")]
    public decimal TotalLibrasBiomasaCosechada { get; set; }

    [JsonPropertyName("factorConversionAlimenticiaFCA")]
    public decimal FactorConversionAlimenticiaFCA { get; set; }

    [JsonPropertyName("clasificacionEficienciaFCA")]
    public string ClasificacionEficienciaFCA { get; set; } = string.Empty;

    [JsonPropertyName("costoPorLibraProducidaRD")]
    public decimal CostoPorLibraProducidaRD { get; set; }

    // Trazabilidad gerencial
    [JsonPropertyName("usuarioPropietarioId")]
    public int UsuarioPropietarioId { get; set; }

    [JsonPropertyName("nombrePropietario")]
    public string NombrePropietario { get; set; } = string.Empty;
}

/// <summary>
/// DTO consolidado global de toda la piscigranja (comparativo de ciclos para el Propietario).
/// </summary>
public class ResumenRentabilidadGranjaDto
{
    [JsonPropertyName("totalCiclosReportados")]
    public int TotalCiclosReportados { get; set; }

    [JsonPropertyName("inversionTotalAlevinesRD")]
    public decimal InversionTotalAlevinesRD { get; set; }

    [JsonPropertyName("inversionTotalAlimentoRD")]
    public decimal InversionTotalAlimentoRD { get; set; }

    [JsonPropertyName("inversionTotalSanidadRD")]
    public decimal InversionTotalSanidadRD { get; set; }

    [JsonPropertyName("costosOperativosTotalesRD")]
    public decimal CostosOperativosTotalesRD { get; set; }

    [JsonPropertyName("ingresosTotalesVentasRD")]
    public decimal IngresosTotalesVentasRD { get; set; }

    [JsonPropertyName("utilidadNetaGlobalRD")]
    public decimal UtilidadNetaGlobalRD { get; set; }

    [JsonPropertyName("margenRentabilidadGlobalPorcentaje")]
    public decimal MargenRentabilidadGlobalPorcentaje { get; set; }

    [JsonPropertyName("totalLibrasAlimentoGranja")]
    public decimal TotalLibrasAlimentoGranja { get; set; }

    [JsonPropertyName("totalLibrasCosechadasGranja")]
    public decimal TotalLibrasCosechadasGranja { get; set; }

    [JsonPropertyName("fcaPromedioPonderadoGranja")]
    public decimal FcaPromedioPonderadoGranja { get; set; }

    [JsonPropertyName("clasificacionEficienciaGlobalFCA")]
    public string ClasificacionEficienciaGlobalFCA { get; set; } = string.Empty;

    [JsonPropertyName("ciclos")]
    public List<ReporteRentabilidadDetalleDto> Ciclos { get; set; } = new();
}
