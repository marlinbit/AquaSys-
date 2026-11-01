using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// <summary>
/// Registro de compras e ingresos a bodega de cargas de alimento balanceado por quintales
/// (convirtiendo 1 qq = 100 lb) y de insumos sanitarios, imputando el gasto en RD$ .
public class EntradaAlmacen : BaseEntity
{
    [Required]
    public int InsumoId { get; set; }
    public virtual Insumo Insumo { get; set; } = null!;

    [Required]
    public DateTime FechaEntrada { get; set; }

    /// <summary>Tipo de entrada: "Alimento por Quintales" o "Insumo Sanitario / Desparasitante" .</summary>
    [Required, MaxLength(50)]
    public string TipoEntrada { get; set; } = "Alimento por Quintales";

    /// <summary>Etapa del alimento comprado: "Iniciador", "Crecimiento" o "Engorde" .</summary>
    [MaxLength(40)]
    public string? EtapaAlimento { get; set; }

    /// <summary>Cantidad comprada en quintales (ej. 10 qq) (> 0 obligatorio).</summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal CantidadQuintales { get; set; }

    /// <summary>Cantidad convertida y sumada al almacén en libras (ej. 10 qq = 1,000 lb) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CantidadLibrasSumadas { get; set; }

    /// <summary>Costo unitario por quintal o unidad (ej. RD$3,600.00) (> 0 obligatorio).</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoUnitario { get; set; }

    /// <summary>Gasto total registrado en RD$ (ej. 10 qq * RD$3,600 = RD$36,000.00) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalGasto { get; set; }

    [MaxLength(150)]
    public string? Proveedor { get; set; }

    [MaxLength(50)]
    public string? NumeroFacturaReferencia { get; set; }

    /// <summary>Solo el rol Propietario / Administrador puede registrar compras.</summary>
    [Required]
    public int UsuarioPropietarioId { get; set; }
    public virtual Usuario UsuarioPropietario { get; set; } = null!;
    // Agrega esto al final de tu clase EntradaAlmacen
    public void ProcesarCalculos()
    {
        if (CantidadQuintales <= 0 || CostoUnitario <= 0)
        {
            throw new ArgumentException("La cantidad y el costo deben ser mayores a cero.");
        }

        // Si es alimento, convertimos quintales a libras (1 qq = 100 lb)
        if (TipoEntrada == "Alimento por Quintales")
        {
            CantidadLibrasSumadas = CantidadQuintales * 100m;
        }
        else
        {
            CantidadLibrasSumadas = CantidadQuintales; // Para insumos por unidad
        }

        // Calculamos el gasto total de la factura
        CostoTotalGasto = CantidadQuintales * CostoUnitario;
    }
}

