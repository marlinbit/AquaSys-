using System.Linq;
using AquaSys.Domain.Exceptions;

namespace AquaSys.Domain.ValueObjects;

/// <summary>
/// Value Object inmutable para números telefónicos de 10 dígitos de República Dominicana (ej. 8296579408).
/// </summary>
public sealed record TelefonoVO
{
    public string Valor { get; }

    public TelefonoVO(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ValidacionDominioException("El teléfono no puede estar vacío.");

        string soloDigitos = new string(valor.Where(char.IsDigit).ToArray());

        if (soloDigitos.Length != 10)
            throw new ValidacionDominioException(
                "El teléfono debe contener exactamente 10 dígitos numéricos (ejemplo: 8296579408).");

        Valor = soloDigitos;
    }

    public override string ToString() => Valor;
}
