using AquaSys.Aplication.Result;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.APPLICATION;

[TestClass]
public class ResultadoTests
{
    [TestMethod]
    public void Resultado_Ok_RetornaExitoVerdadero()
    {
        var res = Resultado.Ok("Operación completada con éxito.");
        Assert.IsTrue(res.Exito);
        Assert.AreEqual("Operación completada con éxito.", res.Mensaje);
    }

    [TestMethod]
    public void Resultado_Falla_RetornaExitoFalso()
    {
        var res = Resultado.Falla("Error de validación.");
        Assert.IsFalse(res.Exito);
        Assert.AreEqual("Error de validación.", res.Mensaje);
    }

    [TestMethod]
    public void ResultadoGenerico_Ok_ContieneDatos()
    {
        var res = Resultado<int>.Ok(42, "Valor obtenido");
        Assert.IsTrue(res.Exito);
        Assert.AreEqual(42, res.Datos);
    }
}

