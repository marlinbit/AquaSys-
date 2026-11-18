using System;

namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Excepción lanzada cuando una lectura de oxígeno cae por debajo del umbral crítico de 4.0 mg/L (RN-04 / HU-05).
/// </summary>
public class OxigenoCriticoException : ReglaNegocioException
{
    public decimal NivelOxigeno { get; }
    public decimal UmbralMinimo { get; }

    public OxigenoCriticoException(decimal nivelOxigeno, decimal umbralMinimo = 4.0m)
        : base("RN-04", $"Alerta crítica: El nivel de oxígeno registrado ({nivelOxigeno:N2} mg/L) es inferior al umbral mínimo de seguridad de {umbralMinimo:N2} mg/L.")
    {
        NivelOxigeno = nivelOxigeno;
        UmbralMinimo = umbralMinimo;
    }
}
