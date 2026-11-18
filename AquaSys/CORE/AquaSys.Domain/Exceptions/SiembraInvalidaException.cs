using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una siembra infringe verificaciones de llenado, oxigenación o costos de alevín (RN-02, RN-03).
/// </summary>
public class SiembraInvalidaException : ReglaNegocioException
{
    public SiembraInvalidaException(string reglaId, string mensaje) 
        : base(reglaId, mensaje)
    {
    }
}
