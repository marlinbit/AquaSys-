using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una pauta, horario o dosis de alimentación infringe la regla RN-04.
/// </summary>
public class DosificacionInvalidaException : ReglaNegocioException
{
    public int DiasEdadLote { get; }
    public decimal? RacionLibras { get; }

    public DosificacionInvalidaException(string mensaje, int diasEdadLote = 0, decimal? racionLibras = null)
        : base("RN-04", mensaje)
    {
        DiasEdadLote = diasEdadLote;
        RacionLibras = racionLibras;
    }
}
