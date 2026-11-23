using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando un muestreo biométrico no cumple las reglas de negocio (RN-07 / HU-07).
/// Requiere estanque en cría, lote activo, cantidad de muestra válida menor o igual a la población y peso conjunto positivo.
/// </summary>
public class MuestreoBiometricoInvalidoException : ReglaNegocioException
{
    public int? EstanqueId { get; }
    public int? LoteId { get; }

    public MuestreoBiometricoInvalidoException(string mensaje, int? estanqueId = null, int? loteId = null)
        : base("RN-07", mensaje)
    {
        EstanqueId = estanqueId;
        LoteId = loteId;
    }
}

