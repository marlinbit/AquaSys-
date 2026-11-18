using System;
using System.Collections.Generic;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando uno o varios parámetros o invariantes del dominio son inválidos.
/// </summary>
public class ValidacionDominioException : DomainException
{
    public List<string> Errores { get; }

    public ValidacionDominioException(string mensaje, List<string>? errores = null)
        : base("ERR-VALIDACION-DOMINIO", mensaje)
    {
        Errores = errores ?? (string.IsNullOrWhiteSpace(mensaje) ? new() : new() { mensaje });
    }
}
