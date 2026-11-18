using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una siembra supera la capacidad física máxima instalada de 10,000 tilapias (RN-01).
/// </summary>
public class CapacidadEstanqueExcedidaException : ReglaNegocioException
{
    public int CantidadIntentada { get; }
    public int CapacidadMaxima { get; }

    public CapacidadEstanqueExcedidaException(int cantidadIntentada, int capacidadMaxima = 10000)
        : base("RN-01", $"La cantidad de alevines ingresada ({cantidadIntentada:N0}) supera la capacidad física máxima instalada del estanque ({capacidadMaxima:N0} tilapias).")
    {
        CantidadIntentada = cantidadIntentada;
        CapacidadMaxima = capacidadMaxima;
    }
}
