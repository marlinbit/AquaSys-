using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Clase base abstracta para todas las excepciones de la capa de Dominio en AquaSys.
/// Garantiza mensajes homogéneos, trazabilidad y códigos de error estandarizados.
/// </summary>
public abstract class DomainException : Exception
{
    /// <summary>Código identificador del error de dominio (ej. 'RN-01', 'RN-04', 'ERR-DOM-001').</summary>
    public string CodigoError { get; }

    /// <summary>Momento en que se produjo la infracción a la regla de dominio (UTC).</summary>
    public DateTime FechaHoraUtc { get; } = DateTime.UtcNow;

    protected DomainException(string codigoError, string mensaje) : base(mensaje)
    {
        CodigoError = string.IsNullOrWhiteSpace(codigoError) ? "ERR-DOMINIO" : codigoError;
    }

    protected DomainException(string codigoError, string mensaje, Exception innerException) 
        : base(mensaje, innerException)
    {
        CodigoError = string.IsNullOrWhiteSpace(codigoError) ? "ERR-DOMINIO" : codigoError;
    }
}
