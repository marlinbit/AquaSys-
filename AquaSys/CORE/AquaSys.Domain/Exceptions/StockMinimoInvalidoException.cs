namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción de dominio lanzada cuando se viola una regla de monitoreo de existencias
/// o configuración de umbrales mínimos preventivos en almacén (HU-10 / RN-05).
/// </summary>
public class StockMinimoInvalidoException : DomainException
{
    public StockMinimoInvalidoException(string mensaje)
        : base("RN-05", mensaje)
    {
    }
}
