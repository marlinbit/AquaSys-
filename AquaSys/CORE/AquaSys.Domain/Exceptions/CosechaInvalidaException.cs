using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una operación de cosecha no cumple las reglas de negocio (HU-08 / RN-07).
/// Controla la coherencia de ejemplares cosechados respecto a la población del lote,
/// la separación obligatoria de biomasa comercial (0.50 a 1.25 lb) frente a rechazo (< 0.50 lb),
/// el cálculo de merma y el estado operativo del estanque tras el cierre de ciclo.
/// </summary>
public class CosechaInvalidaException : ReglaNegocioException
{
    public int? EstanqueId { get; }
    public int? LoteId { get; }

    public CosechaInvalidaException(string mensaje, int? estanqueId = null, int? loteId = null)
        : base("RN-07", mensaje)
    {
        EstanqueId = estanqueId;
        LoteId = loteId;
    }
}
