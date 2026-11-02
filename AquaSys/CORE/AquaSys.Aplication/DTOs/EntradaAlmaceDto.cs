using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class CrearEntradaAlmacenDto
{
    [Required(ErrorMessage = "Debe seleccionar un insumo o alimento.")]
    public int InsumoId { get; set; }

    [Required(ErrorMessage = "La fecha de entrada es obligatoria.")]
    public DateTime FechaEntrada { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Seleccione el tipo de entrada.")]
    public string TipoEntrada { get; set; } = "Alimento por Quintales";

    public string? EtapaAlimento { get; set; }

    [Required(ErrorMessage = "Ingrese la cantidad comprada.")]
    [Range(0.01, 100000, ErrorMessage = "La cantidad debe ser mayor a 0.")]
    public decimal CantidadQuintales { get; set; }

    [Required(ErrorMessage = "Ingrese el costo unitario.")]
    [Range(0.01, 1000000, ErrorMessage = "El costo unitario debe ser mayor a 0.")]
    public decimal CostoUnitario { get; set; } = 3600.00m;

    [MaxLength(150)]
    public string? Proveedor { get; set; }

    [MaxLength(50)]
    public string? NumeroFacturaReferencia { get; set; }

    [Required]
    public int UsuarioPropietarioId { get; set; }
}

public class EditarEntradaAlmacenDto
{
    [Required]
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un insumo o alimento.")]
    public int InsumoId { get; set; }

    [Required(ErrorMessage = "La fecha de entrada es obligatoria.")]
    public DateTime FechaEntrada { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Seleccione el tipo de entrada.")]
    public string TipoEntrada { get; set; } = "Alimento por Quintales";

    public string? EtapaAlimento { get; set; }

    [Required(ErrorMessage = "Ingrese la cantidad.")]
    [Range(0.01, 100000, ErrorMessage = "La cantidad debe ser mayor a 0.")]
    public decimal CantidadQuintales { get; set; }

    [Required(ErrorMessage = "Ingrese el costo unitario.")]
    [Range(0.01, 1000000, ErrorMessage = "El costo unitario debe ser mayor a 0.")]
    public decimal CostoUnitario { get; set; }

    [MaxLength(150)]
    public string? Proveedor { get; set; }

    [MaxLength(50)]
    public string? NumeroFacturaReferencia { get; set; }

    [Required]
    public int UsuarioPropietarioId { get; set; } = 1;
}

public class EntradaAlmacenListadoDto
{
    public int Id { get; set; }
    public int InsumoId { get; set; }
    public DateTime FechaEntrada { get; set; }
    public string CodigoInsumo { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public string TipoEntrada { get; set; } = string.Empty;
    public string? EtapaAlimento { get; set; }
    public decimal CantidadQuintales { get; set; }
    public decimal CantidadLibrasSumadas { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal CostoTotalGasto { get; set; }
    public string? Proveedor { get; set; }
    public string? NumeroFacturaReferencia { get; set; }
    public string NombrePropietario { get; set; } = string.Empty;
}

public class InsumoResumenStockDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string? EtapaAlimento { get; set; }
    public decimal StockActualQuintales { get; set; }
    public decimal StockActualLibras { get; set; }
    public decimal UmbralMinimoLibras { get; set; }
    public decimal UmbralMinimoQuintales { get; set; }
    public bool AlertaStockCriticoActiva { get; set; }
    public decimal CostoReferenciaQuintal { get; set; }
    public decimal CostoPromedioPorLibra { get; set; }
    public bool Activo { get; set; } = true;
}
