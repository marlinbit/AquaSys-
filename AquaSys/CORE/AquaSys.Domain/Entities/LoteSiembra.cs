using System;

namespace AquaSys.Domain.Entities;

/// <summary>
/// HU-02: Registro de recepción y siembra controlada de lotes de alevines de tilapia roja (MOD-01 / EP-01).
/// Extiende y tipifica la entidad Lote para trazabilidad del ciclo de siembra.
/// </summary>
public class LoteSiembra : Lote
{
    public LoteSiembra() : base()
    {
    }
}

