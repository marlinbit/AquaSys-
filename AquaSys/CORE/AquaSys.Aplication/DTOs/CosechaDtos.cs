using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AquaSys.Aplication.DTOs;

/// <summary>
/// DTO de entrada para registrar una cosecha final o parcial de un estanque/lote (HU-08 / RN-07).
/// Permite separar la biomasa comercial apta (0.50 a 1.25 lb) de los ejemplares de rechazo (< 0.50 lb),
/// calcular la tasa de rechazo y merma frente a los alevines sembrados, habilitar stock para la venta
/// y liberar el estanque a Mantenimiento o Disponible si se confirma el cierre definitivo de ciclo.
/// </summary>
public class RegistrarCosechaDto
{
    /// <summary>Identificador del estanque a cosechar (EST-01 a EST-05).</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Debe seleccionar obligatoriamente el estanque a cosechar.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador del estanque debe ser un número entero mayor a cero.")]
    [JsonPropertyName("estanqueId")]
    public int EstanqueId { get; set; }

    /// <summary>Identificador opcional del lote en cría. Si se omite, se vincula automáticamente al lote activo en el estanque.</summary>
    /// <example>1</example>
    [JsonPropertyName("loteId")]
    public int? LoteId { get; set; }

    /// <summary>Fecha y hora en que se realiza la cosecha de peces.</summary>
    /// <example>2026-11-23T08:00:00</example>
    [Required(ErrorMessage = "La fecha y hora de la cosecha es obligatoria.")]
    [JsonPropertyName("fechaCosecha")]
    public DateTime FechaCosecha { get; set; } = DateTime.Now;

    /// <summary>Tipo de cosecha a efectuar: 'Parcial' (despesque selectivo sin vaciar el estanque) o 'Total' (cierre definitivo de ciclo).</summary>
    /// <example>Total</example>
    [Required(ErrorMessage = "Debe indicar el tipo de cosecha ('Parcial' o 'Total').")]
    [MaxLength(30, ErrorMessage = "El tipo de cosecha no puede exceder 30 caracteres.")]
    [JsonPropertyName("tipoCosecha")]
    public string TipoCosecha { get; set; } = "Total";

    /// <summary>Cantidad de tilapias aptas cosechadas dentro del rango comercial óptimo (0.50 a 1.25 lb).</summary>
    /// <example>2500</example>
    [Required(ErrorMessage = "Debe indicar la cantidad de ejemplares comerciales aptos.")]
    [Range(0, 10000, ErrorMessage = "La cantidad de ejemplares aptos no puede ser negativa ni superar la capacidad del estanque.")]
    [JsonPropertyName("ejemplaresComercialesAptos")]
    public int EjemplaresComercialesAptos { get; set; }

    /// <summary>Peso conjunto total en libras de la biomasa comercial apta clasificada (0.50 a 1.25 lb).</summary>
    /// <example>2125.00</example>
    [Required(ErrorMessage = "Debe indicar las libras de biomasa comercial apta.")]
    [Range(0.0, 100000.0, ErrorMessage = "Las libras de biomasa comercial apta deben ser iguales o mayores a cero.")]
    [JsonPropertyName("librasBiomasaComercialApta")]
    public decimal LibrasBiomasaComercialApta { get; set; }

    /// <summary>Cantidad de tilapias de rechazo o merma biológica (< 0.50 lb por pez o ejemplares deformes/no comerciales).</summary>
    /// <example>200</example>
    [Range(0, 10000, ErrorMessage = "La cantidad de ejemplares de rechazo no puede ser negativa ni superar la capacidad del estanque.")]
    [JsonPropertyName("ejemplaresRechazo")]
    public int EjemplaresRechazo { get; set; } = 0;

    /// <summary>Peso conjunto total en libras de los ejemplares de rechazo (< 0.50 lb).</summary>
    /// <example>70.00</example>
    [Range(0.0, 100000.0, ErrorMessage = "Las libras de biomasa de rechazo no pueden ser negativas.")]
    [JsonPropertyName("librasBiomasaRechazo")]
    public decimal LibrasBiomasaRechazo { get; set; } = 0.00m;

    /// <summary>Confirma el cierre definitivo del ciclo biológico del lote (HU-08 Escenario 3). Si es true, finaliza el lote y desocupa el estanque.</summary>
    /// <example>true</example>
    [JsonPropertyName("confirmaCierreCiclo")]
    public bool ConfirmaCierreCiclo { get; set; } = false;

    /// <summary>Estado al que pasa el estanque tras el cierre de ciclo: 'Mantenimiento' (limpieza/desinfección de geomembrana) o 'Disponible'.</summary>
    /// <example>Mantenimiento</example>
    [MaxLength(30, ErrorMessage = "El nuevo estado del estanque no puede exceder 30 caracteres.")]
    [JsonPropertyName("nuevoEstadoEstanque")]
    public string? NuevoEstadoEstanque { get; set; } = "Mantenimiento";

    /// <summary>Observaciones adicionales sobre la calidad del pescado, tallas observadas o condiciones de la cosecha.</summary>
    /// <example>Cosecha final tras 6.5 meses de cultivo. Tilapias con coloración roja viva uniforme y excelente textura.</example>
    [MaxLength(300, ErrorMessage = "Las observaciones no pueden superar los 300 caracteres.")]
    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    /// <summary>Identificador del operario / Encargado de Crianza o Administrador responsable de la cosecha.</summary>
    /// <example>2</example>
    [JsonPropertyName("usuarioId")]
    public int UsuarioId { get; set; } = 2;
}

/// <summary>
/// DTO con el detalle exhaustivo de la cosecha procesada, métricas de rendimiento y acreditación para venta (HU-08).
/// </summary>
public class CosechaDetalleDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("fechaCosecha")]
    public DateTime FechaCosecha { get; set; }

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

    [JsonPropertyName("diasCultivoCiclo")]
    public int DiasCultivoCiclo { get; set; }

    [JsonPropertyName("tipoCosecha")]
    public string TipoCosecha { get; set; } = "Total";

    [JsonPropertyName("poblacionInicialReferencia")]
    public int PoblacionInicialReferencia { get; set; }

    [JsonPropertyName("poblacionRestanteLote")]
    public int PoblacionRestanteLote { get; set; }

    [JsonPropertyName("ejemplaresComercialesAptos")]
    public int EjemplaresComercialesAptos { get; set; }

    [JsonPropertyName("librasBiomasaComercialApta")]
    public decimal LibrasBiomasaComercialApta { get; set; }

    [JsonPropertyName("pesoPromedioAptoLibras")]
    public decimal PesoPromedioAptoLibras { get; set; }

    [JsonPropertyName("ejemplaresRechazo")]
    public int EjemplaresRechazo { get; set; }

    [JsonPropertyName("librasBiomasaRechazo")]
    public decimal LibrasBiomasaRechazo { get; set; }

    [JsonPropertyName("pesoPromedioRechazoLibras")]
    public decimal PesoPromedioRechazoLibras { get; set; }

    [JsonPropertyName("totalEjemplaresCosechados")]
    public int TotalEjemplaresCosechados { get; set; }

    [JsonPropertyName("totalLibrasCosechadas")]
    public decimal TotalLibrasCosechadas { get; set; }

    [JsonPropertyName("porcentajeBiomasaComercial")]
    public decimal PorcentajeBiomasaComercial { get; set; }

    [JsonPropertyName("tasaRechazoPorcentaje")]
    public decimal TasaRechazoPorcentaje { get; set; }

    [JsonPropertyName("mermaEjemplares")]
    public int MermaEjemplares { get; set; }

    [JsonPropertyName("porcentajeMerma")]
    public decimal PorcentajeMerma { get; set; }

    [JsonPropertyName("librasHabilitadasParaVenta")]
    public decimal LibrasHabilitadasParaVenta { get; set; }

    [JsonPropertyName("librasDisponiblesActuales")]
    public decimal LibrasDisponiblesActuales { get; set; }

    [JsonPropertyName("biomasaComercialAcumuladaLote")]
    public decimal BiomasaComercialAcumuladaLote { get; set; }

    [JsonPropertyName("confirmaCierreCiclo")]
    public bool ConfirmaCierreCiclo { get; set; }

    [JsonPropertyName("nuevoEstadoEstanque")]
    public string? NuevoEstadoEstanque { get; set; }

    [JsonPropertyName("estadoLoteResultante")]
    public string EstadoLoteResultante { get; set; } = string.Empty;

    [JsonPropertyName("estadoEstanqueResultante")]
    public string EstadoEstanqueResultante { get; set; } = string.Empty;

    [JsonPropertyName("observaciones")]
    public string? Observaciones { get; set; }

    [JsonPropertyName("usuarioResponsableId")]
    public int UsuarioResponsableId { get; set; }

    [JsonPropertyName("nombreUsuarioResponsable")]
    public string NombreUsuarioResponsable { get; set; } = string.Empty;

    [JsonPropertyName("mensajeEvaluacion")]
    public string MensajeEvaluacion { get; set; } = string.Empty;
}

/// <summary>
/// DTO con el resumen histórico consolidado de cosechas para un lote (HU-08).
/// </summary>
public class ResumenCosechasLoteDto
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

    [JsonPropertyName("fechaSiembra")]
    public DateTime FechaSiembra { get; set; }

    [JsonPropertyName("fechaCierreCiclo")]
    public DateTime? FechaCierreCiclo { get; set; }

    [JsonPropertyName("diasCultivoCiclo")]
    public int DiasCultivoCiclo { get; set; }

    [JsonPropertyName("poblacionInicial")]
    public int PoblacionInicial { get; set; }

    [JsonPropertyName("poblacionVivaActual")]
    public int PoblacionVivaActual { get; set; }

    [JsonPropertyName("totalCosechasRealizadas")]
    public int TotalCosechasRealizadas { get; set; }

    [JsonPropertyName("totalEjemplaresCosechados")]
    public int TotalEjemplaresCosechados { get; set; }

    [JsonPropertyName("totalLibrasAptasCosechadas")]
    public decimal TotalLibrasAptasCosechadas { get; set; }

    [JsonPropertyName("totalLibrasRechazoCosechadas")]
    public decimal TotalLibrasRechazoCosechadas { get; set; }

    [JsonPropertyName("totalLibrasCosechadas")]
    public decimal TotalLibrasCosechadas { get; set; }

    [JsonPropertyName("porcentajeBiomasaComercialGlobal")]
    public decimal PorcentajeBiomasaComercialGlobal { get; set; }

    [JsonPropertyName("tasaRechazoGlobalPorcentaje")]
    public decimal TasaRechazoGlobalPorcentaje { get; set; }

    [JsonPropertyName("mermaTotalEjemplares")]
    public int MermaTotalEjemplares { get; set; }

    [JsonPropertyName("porcentajeMermaGlobal")]
    public decimal PorcentajeMermaGlobal { get; set; }

    [JsonPropertyName("tasaSupervivenciaGlobalPorcentaje")]
    public decimal TasaSupervivenciaGlobalPorcentaje { get; set; }

    [JsonPropertyName("saldoLibrasDisponiblesVenta")]
    public decimal SaldoLibrasDisponiblesVenta { get; set; }

    [JsonPropertyName("estadoLote")]
    public string EstadoLote { get; set; } = string.Empty;

    [JsonPropertyName("cosechas")]
    public List<CosechaDetalleDto> Cosechas { get; set; } = new();
}
