using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una operación viola una regla de negocio oficial de la piscigranja (RN-01 a RN-10).
/// </summary>
public class ReglaNegocioException : DomainException
{
    public string ReglaId { get; }

    public ReglaNegocioException(string reglaId, string mensaje) 
        : base(reglaId, mensaje)
    {
        ReglaId = reglaId;
    }

    public ReglaNegocioException(string reglaId, string mensaje, Exception innerException) 
        : base(reglaId, mensaje, innerException)
    {
        ReglaId = reglaId;
    }
}
