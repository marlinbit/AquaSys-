using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una operación de venta y despacho de tilapia no cumple las reglas de negocio (HU-11 / RN-08).
/// Valida el pesaje positivo, las bandas autorizadas de precio por modalidad comercial (Viva: RD$110-RD$130; Procesada: RD$170)
/// y la disponibilidad de biomasa comercial cosechada en el lote o estanque de origen.
/// </summary>
public class VentaInvalidaException : ReglaNegocioException
{
    public string? ModalidadComercial { get; }
    public decimal? PrecioPorLibra { get; }

    public VentaInvalidaException(string mensaje, string? modalidadComercial = null, decimal? precioPorLibra = null)
        : base("RN-08", mensaje)
    {
        ModalidadComercial = modalidadComercial;
        PrecioPorLibra = precioPorLibra;
    }
}
