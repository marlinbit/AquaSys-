using AquaSys.Aplication.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.APPLICATION;

[TestClass]
public class SeguridadUsuariosTests
{
    [TestMethod]
    public void HashearYVerificarPassword_PBKDF2_CoincideConClaveCorrectaYRechazaIncorrecta()
    {
        string hash1 = SeguridadUsuarios.HashearPassword("MiClaveSegura2026");
        string hash2 = SeguridadUsuarios.HashearPassword("MiClaveSegura2026");

        Assert.IsTrue(hash1.StartsWith("PBKDF2$"));
        Assert.AreNotEqual(hash1, hash2, "Cada hash debe tener una sal aleatoria distinta.");
        Assert.IsTrue(SeguridadUsuarios.VerificarPassword("MiClaveSegura2026", hash1));
        Assert.IsTrue(SeguridadUsuarios.VerificarPassword("MiClaveSegura2026", hash2));
        Assert.IsFalse(SeguridadUsuarios.VerificarPassword("otraClave", hash1));
    }

    [TestMethod]
    public void TryNormalizarRol_AceptaListaCerradaSinTildesYRechazaOtrosValores()
    {
        Assert.IsTrue(SeguridadUsuarios.TryNormalizarRol("administrador", out string rolAdmin));
        Assert.AreEqual("Administrador", rolAdmin);

        Assert.IsTrue(SeguridadUsuarios.TryNormalizarRol("Encargado de Crianza", out string rolCrianza));
        Assert.AreEqual("Encargado de Crianza", rolCrianza);

        Assert.IsTrue(SeguridadUsuarios.TryNormalizarRol("Encargado de Ventas", out string rolVentas));
        Assert.AreEqual("Encargado de Ventas", rolVentas);

        Assert.IsFalse(SeguridadUsuarios.TryNormalizarRol("Piloto Espacial", out _));
        Assert.IsFalse(SeguridadUsuarios.TryNormalizarRol("Propietario / Administrador", out _));
    }

    [TestMethod]
    public void TryNormalizarDepartamento_AceptaListaCerradaSinTildesYRechazaConTildeOInventados()
    {
        Assert.IsTrue(SeguridadUsuarios.TryNormalizarDepartamento("gestion administrativa", out string d1));
        Assert.AreEqual("Gestion Administrativa", d1);

        Assert.IsTrue(SeguridadUsuarios.TryNormalizarDepartamento("Produccion y Crianza", out string d2));
        Assert.AreEqual("Produccion y Crianza", d2);

        Assert.IsTrue(SeguridadUsuarios.TryNormalizarDepartamento("Ventas y Despacho", out string d3));
        Assert.AreEqual("Ventas y Despacho", d3);

        Assert.IsFalse(SeguridadUsuarios.TryNormalizarDepartamento("Gestión Administrativa", out _));
        Assert.IsFalse(SeguridadUsuarios.TryNormalizarDepartamento("Departamento Inventado", out _));
    }

    [TestMethod]
    public void EsRolAdministrador_ReconoceAdminDelCatalogoYPropietarioSeed()
    {
        Assert.IsTrue(SeguridadUsuarios.EsRolAdministrador("Administrador"));
        Assert.IsTrue(SeguridadUsuarios.EsRolAdministrador("Propietario / Administrador"));
        Assert.IsFalse(SeguridadUsuarios.EsRolAdministrador("Encargado de Crianza"));
        Assert.IsFalse(SeguridadUsuarios.EsRolAdministrador("Encargado de Ventas"));
    }
}
