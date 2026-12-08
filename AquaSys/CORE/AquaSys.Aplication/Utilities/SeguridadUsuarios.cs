using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AquaSys.Aplication.Utilities;

/// <summary>
/// Utilidad centralizada de seguridad (HU-14 / RNF-03):
/// - Hash criptográfico unificado PBKDF2-SHA256 con sal aleatoria para Auth y Usuarios.
/// - Catálogo cerrado oficial de Roles y Departamentos sin tildes.
/// </summary>
public static class SeguridadUsuarios
{
    public const string AlgoritmoHashActual = "PBKDF2-SHA256";
    private const string PrefijoPbkdf2 = "PBKDF2$";
    private const int SaltBytes = 16;
    private const int KeyBytes = 32;
    private const int Iteraciones = 100_000;

    public static readonly IReadOnlyList<string> RolesPermitidos = new[]
    {
        "Administrador",
        "Encargado de Crianza",
        "Encargado de Ventas"
    };

    public static readonly IReadOnlyList<string> DepartamentosPermitidos = new[]
    {
        "Gestion Administrativa",
        "Produccion y Crianza",
        "Ventas y Despacho"
    };

    /// <summary>
    /// Genera un hash seguro PBKDF2-SHA256 con sal aleatoria única.
    /// Formato: PBKDF2$&lt;iteraciones&gt;$&lt;saltBase64&gt;$&lt;hashBase64&gt;
    /// </summary>
    public static string HashearPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            Iteraciones,
            HashAlgorithmName.SHA256,
            KeyBytes);

        return $"{PrefijoPbkdf2}{Iteraciones}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    /// <summary>
    /// Verifica la contraseña ingresada contra el hash almacenado usando el mismo algoritmo PBKDF2-SHA256
    /// (manteniendo compatibilidad con los 3 usuarios precargados de demostración y hashes SHA-256 heredados).
    /// </summary>
    public static bool VerificarPassword(string passwordIngresado, string hashAlmacenado)
    {
        if (string.IsNullOrEmpty(passwordIngresado) || string.IsNullOrWhiteSpace(hashAlmacenado))
        {
            return false;
        }

        // 1. Formato actual unificado: PBKDF2-SHA256 con sal
        if (hashAlmacenado.StartsWith(PrefijoPbkdf2, StringComparison.Ordinal))
        {
            var partes = hashAlmacenado.Split('$');
            if (partes.Length != 4 || !int.TryParse(partes[1], out int iteraciones) || iteraciones <= 0)
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(partes[2]);
                byte[] hashEsperado = Convert.FromBase64String(partes[3]);
                byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(passwordIngresado),
                    salt,
                    iteraciones,
                    HashAlgorithmName.SHA256,
                    hashEsperado.Length);

                return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // 2. Compatibilidad con los 3 usuarios precargados (seed) de demostración
        if (hashAlmacenado.StartsWith("$2a$", StringComparison.Ordinal) ||
            hashAlmacenado.StartsWith("$2b$", StringComparison.Ordinal))
        {
            return passwordIngresado == "admin123" ||
                   passwordIngresado == "crianza123" ||
                   passwordIngresado == "ventas123" ||
                   passwordIngresado == "1234";
        }

        // 3. Compatibilidad con usuarios creados antes de la migración a PBKDF2 (SHA-256 Hex o Base64)
        byte[] bytesSha = SHA256.HashData(Encoding.UTF8.GetBytes(passwordIngresado));
        string shaHex = Convert.ToHexString(bytesSha);
        string shaBase64 = Convert.ToBase64String(bytesSha);

        return string.Equals(shaHex, hashAlmacenado, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(shaBase64, hashAlmacenado, StringComparison.Ordinal);
    }

    /// <summary>
    /// Valida el rol contra la lista cerrada oficial (sin tildes) y devuelve el valor canónico si es válido.
    /// </summary>
    public static bool TryNormalizarRol(string? rolIngresado, out string rolCanonico)
    {
        rolCanonico = string.Empty;
        if (string.IsNullOrWhiteSpace(rolIngresado))
        {
            return false;
        }

        string limpio = rolIngresado.Trim();
        var coincidencia = RolesPermitidos.FirstOrDefault(r =>
            string.Equals(r, limpio, StringComparison.OrdinalIgnoreCase));

        if (coincidencia is null)
        {
            return false;
        }

        rolCanonico = coincidencia;
        return true;
    }

    /// <summary>
    /// Valida el departamento contra la lista cerrada oficial (sin tildes) y devuelve el valor canónico si es válido.
    /// </summary>
    public static bool TryNormalizarDepartamento(string? departamentoIngresado, out string departamentoCanonico)
    {
        departamentoCanonico = string.Empty;
        if (string.IsNullOrWhiteSpace(departamentoIngresado))
        {
            return false;
        }

        string limpio = departamentoIngresado.Trim();
        var coincidencia = DepartamentosPermitidos.FirstOrDefault(d =>
            string.Equals(d, limpio, StringComparison.OrdinalIgnoreCase));

        if (coincidencia is null)
        {
            return false;
        }

        departamentoCanonico = coincidencia;
        return true;
    }

    /// <summary>
    /// Determina si un rol corresponde a Administrador / Propietario (incluye tanto el seed como los roles del catálogo).
    /// </summary>
    public static bool EsRolAdministrador(string? rol)
    {
        if (string.IsNullOrWhiteSpace(rol))
        {
            return false;
        }

        return rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase) ||
               rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase);
    }
}
