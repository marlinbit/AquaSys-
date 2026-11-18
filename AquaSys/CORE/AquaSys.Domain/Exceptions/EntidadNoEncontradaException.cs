using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando no se localiza una entidad requerida en el contexto de negocio.
/// </summary>
public class EntidadNoEncontradaException : DomainException
{
    public string NombreEntidad { get; }
    public object Identificador { get; }

    public EntidadNoEncontradaException(string nombreEntidad, object identificador)
        : base("ERR-404", $"No se encontró la entidad '{nombreEntidad}' con identificador '{identificador}'.")
    {
        NombreEntidad = nombreEntidad;
        Identificador = identificador;
    }

    public EntidadNoEncontradaException(string nombreEntidad, object identificador, string mensajePersonalizado)
        : base("ERR-404", mensajePersonalizado)
    {
        NombreEntidad = nombreEntidad;
        Identificador = identificador;
    }
}
