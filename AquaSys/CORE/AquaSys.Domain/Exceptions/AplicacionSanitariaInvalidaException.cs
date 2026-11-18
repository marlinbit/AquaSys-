using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una aplicación sanitaria o desparasitante no cumple las reglas de negocio (RN-06).
/// Requiere detección de anomalía, síntoma obligatorio, estanque en cría y dosis válida.
/// </summary>
public class AplicacionSanitariaInvalidaException : ReglaNegocioException
{
    public int? EstanqueId { get; }
    public string? Sintoma { get; }

    public AplicacionSanitariaInvalidaException(string mensaje, int? estanqueId = null, string? sintoma = null)
        : base("RN-06", mensaje)
    {
        EstanqueId = estanqueId;
        Sintoma = sintoma;
    }
}
