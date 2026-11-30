using System.Text.RegularExpressions;
using AquaSys.Domain.Exceptions;

namespace AquaSys.Domain.ValueObjects;

/// <summary>
/// Value Object inmutable para el folio correlativo único de comprobante de venta (HU-11 / HU-12).
/// Formato estándar: VTA-YYYYMMDD-XXX (ejemplo: VTA-20261129-001).
/// </summary>
public sealed record FolioComprobanteVO
{
    private static readonly Regex FormatoValido = new(@"^VTA-\d{8}-\d{3}$", RegexOptions.Compiled);

    public string Valor { get; }

    public FolioComprobanteVO(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ValidacionDominioException("El folio del comprobante es obligatorio.");

        string normalizado = valor.Trim().ToUpperInvariant();

        if (!FormatoValido.IsMatch(normalizado))
            throw new ValidacionDominioException(
                "El folio del comprobante debe cumplir el formato 'VTA-YYYYMMDD-XXX' (ejemplo: VTA-20261129-001).");

        Valor = normalizado;
    }

    public override string ToString() => Valor;
}
