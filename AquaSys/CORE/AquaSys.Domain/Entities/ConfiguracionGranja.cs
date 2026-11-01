using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;

public class ConfiguracionGranja: BaseEntity
{
    [Required, MaxLength(150)]
    public string NombreComercial { get; set; } = "Pescadería Santana (Finca Santana)";

    [Required, MaxLength(250)]
    public string ActividadProductiva { get; set; } = "Producción acuícola intensiva y venta directa al por mayor y al detalle, en pie (viva) o procesada";

    [Required, MaxLength(150)]
    public string ContactoResponsable { get; set; } = "Encargado de Producción y Crianza / Administración";

    [Required, MaxLength(30)]
    public string TelefonoContacto { get; set; } = "(829) 657-9408";

    [Required, MaxLength(250)]
    public string DireccionFisica { get; set; } = "Colonia Plaza Cacique, Finca Santana, Neyba, Provincia Baoruco, República Dominicana";

    /// <summary>Latitud geográfica: 18.5079556 (18°30'28.64" N) .</summary>
    [Column(TypeName = "decimal(10,7)")]
    public decimal Latitud { get; set; } = 18.5079556m;

    /// <summary>Longitud geográfica: -71.4373283 (71°26'14.381" O) .</summary>
    [Column(TypeName = "decimal(10,7)")]
    public decimal Longitud { get; set; } = -71.4373283m;

    public int TotalEstanquesInstalados { get; set; } = 5;

    /// <summary>Equivalente en libras de la medida dosificadora (vasito) usada en el primer mes .</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal EquivalenteLibrasVasito { get; set; } = 0.08m;

    /// <summary>Factor de conversión exacto: 1 quintal (qq) = 100 libras (lb)</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal LibrasPorQuintal { get; set; } = 100.00m;

    // Bandas de precios parametrizables 
    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoMinimoAlevin { get; set; } = 5.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoMaximoAlevin { get; set; } = 8.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal PrecioMinimoLibraViva { get; set; } = 110.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal PrecioMaximoLibraViva { get; set; } = 130.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal PrecioFijoLibraProcesada { get; set; } = 170.00m;

    // Parámetros biológicos del ciclo
    [Column(TypeName = "decimal(12,2)")]
    public decimal PesoComercialMinimoLb { get; set; } = 0.50m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal PesoComercialMaximoLb { get; set; } = 1.25m;

    public int DuracionCicloMinimoMeses { get; set; } = 6;
    public int DuracionCicloMaximoMeses { get; set; } = 7;
}

