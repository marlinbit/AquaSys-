using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Representa cada ítem en el almacén: alimento balanceado por etapa (Iniciador, Crecimiento, Engorde)
/// manejado en quintales y libras (1 qq = 100 lb), e insumos sanitarios (desparasitantes),
/// con alertas preventivas de stock mínimo .
public class Insumo : BaseEntity
{
    [Required, MaxLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string NombreProducto { get; set; } = string.Empty;

    /// <summary>Categoría: "Alimento Balanceado" o "Insumo Sanitario / Desparasitante" </summary>
    [Required, MaxLength(50)]
    public string Categoria { get; set; } = "Alimento Balanceado";

    /// <summary>Para alimentos: "Iniciador", "Crecimiento" o "Engorde" </summary>
    [MaxLength(40)]
    public string? EtapaAlimento { get; set; }

    // Existencias expresadas simultáneamente en libras y quintales (HU-10, Escenario 1; RN-05)
    /// <summary>Saldo exacto disponible en libras (1 qq = 100 lb) </summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal StockActualLibras { get; set; } = 0.00m;

    /// <summary>Saldo exacto disponible expresado en quintales (StockActualLibras / 100) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal StockActualQuintales { get; set; } = 0.00m;

    // Umbral mínimo configurable para alertas preventivas (HU-10, Escenario 2 y 3)
    /// <summary>Umbral mínimo en quintales (ej. 5 qq para engorde) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal UmbralMinimoQuintales { get; set; } = 5.00m;

    /// <summary>Umbral mínimo en libras (ej. 500 lb para engorde) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal UmbralMinimoLibras { get; set; } = 500.00m;

    /// <summary>Alerta visual de "Stock crítico" activa cuando StockActualLibras &lt; UmbralMinimoLibras .</summary>
    public bool AlertaStockCriticoActiva { get; set; } = false;

    // Costos de referencia (~RD$3,600 por quintal según documento) 
    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoReferenciaQuintal { get; set; } = 3600.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoPromedioPorLibra { get; set; } = 36.00m;

    public bool Activo { get; set; } = true;

    // Propiedades de navegación
    public virtual ICollection<EntradaAlmacen> EntradasAlmacen { get; set; } = new List<EntradaAlmacen>();
    public virtual ICollection<RegistroAlimentacion> ConsumosAlimentacion { get; set; } = new List<RegistroAlimentacion>();
    public virtual ICollection<AplicacionSanitaria> ConsumosSanitarios { get; set; } = new List<AplicacionSanitaria>();

    // Métodos de dominio (HU-03 / RN-05)
    public bool TieneStockSuficiente(decimal librasRequeridas)
    {
        return StockActualLibras >= librasRequeridas;
    }

    public void DescontarStockLibras(decimal librasADescontar, decimal librasPorQuintal = 100.00m)
    {
        if (librasADescontar <= 0)
        {
            throw new InvalidOperationException("La cantidad de libras a descontar debe ser mayor a cero.");
        }

        if (StockActualLibras < librasADescontar)
        {
            throw new InvalidOperationException($"Existencias insuficientes en bodega: El insumo '{NombreProducto}' cuenta con {StockActualLibras:N2} lb disponibles ({StockActualQuintales:N2} qq), pero se intentó descontar {librasADescontar:N2} lb.");
        }

        StockActualLibras = Math.Round(StockActualLibras - librasADescontar, 2);
        StockActualQuintales = Math.Round(StockActualLibras / librasPorQuintal, 2);
        AlertaStockCriticoActiva = StockActualLibras < UmbralMinimoLibras;
        FechaUltimaModificacion = DateTime.Now;
        Sincronizado = false;
    }

    // Métodos de dominio (HU-10 / RN-05)
    public void ActualizarUmbralMinimo(decimal umbralMinimoQuintales, decimal librasPorQuintal = 100.00m)
    {
        if (umbralMinimoQuintales <= 0)
        {
            throw new AquaSys.Domain.Exceptions.StockMinimoInvalidoException(
                AquaSys.Domain.Exceptions.MensajesDominio.UmbralMinimoInvalido);
        }

        UmbralMinimoQuintales = Math.Round(umbralMinimoQuintales, 2);
        UmbralMinimoLibras = Math.Round(umbralMinimoQuintales * librasPorQuintal, 2);
        AlertaStockCriticoActiva = StockActualLibras < UmbralMinimoLibras;
        FechaUltimaModificacion = DateTime.Now;
        Sincronizado = false;
    }

    public string ObtenerNivelAlertaStock()
    {
        if (StockActualLibras <= 0) return "Agotado";
        if (StockActualLibras < UmbralMinimoLibras) return "Stock Crítico";
        if (StockActualLibras <= Math.Round(UmbralMinimoLibras * 1.25m, 2)) return "Alerta Preventiva";
        return "Óptimo";
    }
}

