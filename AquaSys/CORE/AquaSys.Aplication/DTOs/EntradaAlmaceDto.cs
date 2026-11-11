using System;
using System.ComponentModel.DataAnnotations;

namespace AquaSys.Aplication.DTOs;

public class CrearEntradaAlmacenDto
{
    [Required(ErrorMessage = "Debe seleccionar un insumo o alimento válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un insumo o alimento válido.")]
    public int? InsumoId { get; set; }

    [Required(ErrorMessage = "Debe indicar una fecha de entrada válida.")]
    public DateTime? FechaEntrada { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Debe seleccionar el tipo de entrada ('Alimento por Quintales' o 'Insumo Sanitario / Desparasitante').")]
    public string TipoEntrada { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una etapa de alimento válida (Iniciador, Crecimiento o Engorde). No se puede dejar vacía.")]
    public string? EtapaAlimento { get; set; }

    [Required(ErrorMessage = "Debe ingresar una cantidad válida en quintales o libras mayor a cero.")]
    [Range(0.01, 100000, ErrorMessage = "La cantidad de quintales debe ser mayor a 0 y un número válido.")]
    public decimal? CantidadQuintales { get; set; }

    [Required(ErrorMessage = "Debe ingresar un costo unitario válido mayor a cero.")]
    [Range(0.01, 1000000, ErrorMessage = "El costo unitario debe ser mayor a 0 y un valor monetario válido.")]
    public decimal? CostoUnitario { get; set; }

    [Required(ErrorMessage = "Debe indicar el nombre del proveedor o suplidor.")]
    [MaxLength(150, ErrorMessage = "El nombre del proveedor no puede superar los 150 caracteres.")]
    public string? Proveedor { get; set; }

    [MaxLength(50, ErrorMessage = "El número de factura o referencia no puede superar los 50 caracteres.")]
    public string? NumeroFacturaReferencia { get; set; }

    public int UsuarioPropietarioId { get; set; } = 1;
}

public class EditarEntradaAlmacenDto
{
    [Required(ErrorMessage = "El identificador (id) de la entrada es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El identificador de la entrada debe ser un número válido mayor a cero.")]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un insumo o alimento válido.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un insumo o alimento válido.")]
    public int? InsumoId { get; set; }

    [Required(ErrorMessage = "Debe indicar una fecha de entrada válida.")]
    public DateTime? FechaEntrada { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Debe seleccionar un tipo de entrada válido ('Alimento por Quintales' o 'Insumo Sanitario / Desparasitante').")]
    public string TipoEntrada { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar una etapa de alimento válida (Iniciador, Crecimiento o Engorde). No puede dejar este campo vacío.")]
    public string? EtapaAlimento { get; set; }

    [Required(ErrorMessage = "Debe ingresar una cantidad válida en quintales o libras mayor a cero.")]
    [Range(0.01, 100000, ErrorMessage = "La cantidad de quintales debe ser mayor a 0 y un número válido.")]
    public decimal? CantidadQuintales { get; set; }

    [Required(ErrorMessage = "Debe ingresar un costo unitario válido mayor a cero.")]
    [Range(0.01, 1000000, ErrorMessage = "El costo unitario debe ser mayor a 0 y un valor monetario válido.")]
    public decimal? CostoUnitario { get; set; }

    [Required(ErrorMessage = "Debe indicar el nombre del proveedor o suplidor.")]
    [MaxLength(150, ErrorMessage = "El nombre del proveedor no puede superar los 150 caracteres.")]
    public string? Proveedor { get; set; }

    [MaxLength(50, ErrorMessage = "El número de factura o referencia no puede superar los 50 caracteres.")]
    public string? NumeroFacturaReferencia { get; set; }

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
