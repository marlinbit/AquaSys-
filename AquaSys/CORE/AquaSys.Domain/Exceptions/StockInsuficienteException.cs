using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una ración de alimento o salida de almacén supera las existencias disponibles (RN-05).
/// </summary>
public class StockInsuficienteException : ReglaNegocioException
{
    public string NombreInsumo { get; }
    public decimal CantidadSolicitadaLibras { get; }
    public decimal StockDisponibleLibras { get; }

    public StockInsuficienteException(string nombreInsumo, decimal cantidadSolicitadaLibras, decimal stockDisponibleLibras)
        : base("RN-05", $"Existencias insuficientes en almacén para '{nombreInsumo}'. Cantidad requerida: {cantidadSolicitadaLibras:N2} lb; Stock disponible: {stockDisponibleLibras:N2} lb. Debe registrar primero la entrada de quintales.")
    {
        NombreInsumo = nombreInsumo;
        CantidadSolicitadaLibras = cantidadSolicitadaLibras;
        StockDisponibleLibras = stockDisponibleLibras;
    }
}
