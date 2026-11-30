using System.Text.RegularExpressions;
using AquaSys.Domain.Exceptions;

namespace AquaSys.Domain.ValueObjects;

/// <summary>
/// Value Object inmutable para el código identificador de un estanque de Granja Santana (ej. EST-01 a EST-05).
/// </summary>
public sealed record CodigoEstanqueVO
{
    private static readonly Regex FormatoValido = new(@"^EST-\d{2}$", RegexOptions.Compiled);

    public string Valor { get; }

    public CodigoEstanqueVO(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ValidacionDominioException("El código del estanque es obligatorio.");

        string normalizado = valor.Trim().ToUpperInvariant();

        if (!FormatoValido.IsMatch(normalizado))
            throw new ValidacionDominioException(
                "El código del estanque debe cumplir el formato 'EST-XX' (ejemplo: EST-01).");

        Valor = normalizado;
    }

    public override string ToString() => Valor;
}
