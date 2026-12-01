namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción de dominio lanzada cuando se viola una regla de cálculo o acceso del
/// Reporte Gerencial de Rentabilidad Neta y Factor de Conversión Alimenticia (HU-13 / RN-09).
/// </summary>
public class RentabilidadInvalidaException : DomainException
{
    public RentabilidadInvalidaException(string mensaje)
        : base("RN-09", mensaje)
    {
    }
}
