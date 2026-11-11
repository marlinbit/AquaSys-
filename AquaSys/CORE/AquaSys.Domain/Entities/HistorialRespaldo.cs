using System;

namespace AquaSys.Domain.Entities;

/// <summary>
/// HU-15 / Escenario 2: Especialización de entidad para el historial de respaldos íntegros y comprimidos.
/// Extiende RespaldoDatos para trazabilidad y auditoría.
/// </summary>
public class HistorialRespaldo : RespaldoDatos
{
    public HistorialRespaldo() : base()
    {
    }
}

