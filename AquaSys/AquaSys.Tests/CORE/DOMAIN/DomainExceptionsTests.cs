using System;
using AquaSys.Aplication.Result;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para la jerarquía de excepciones de dominio homogéneas
/// y el mapeo genérico de resultados con TResult / Resultado&lt;T&gt;.
/// </summary>
[TestClass]
public class DomainExceptionsTests
{
    [TestMethod]
    public void CapacidadEstanqueExcedidaException_GeneraCodigoRN01()
    {
        var ex = new CapacidadEstanqueExcedidaException(12000, 10000);

        Assert.AreEqual("RN-01", ex.CodigoError);
        Assert.AreEqual(12000, ex.CantidadIntentada);
        Assert.AreEqual(10000, ex.CapacidadMaxima);
        Assert.IsTrue(ex.Message.Contains("12,000"));
    }

    [TestMethod]
    public void OxigenoCriticoException_GeneraCodigoRN04()
    {
        var ex = new OxigenoCriticoException(3.2m, 4.0m);

        Assert.AreEqual("RN-04", ex.CodigoError);
        Assert.AreEqual(3.2m, ex.NivelOxigeno);
        Assert.IsTrue(ex.Message.Contains("3.20"));
    }

    [TestMethod]
    public void StockInsuficienteException_GeneraCodigoRN05()
    {
        var ex = new StockInsuficienteException("Alimento Engorde", 25.0m, 10.0m);

        Assert.AreEqual("RN-05", ex.CodigoError);
        Assert.AreEqual("Alimento Engorde", ex.NombreInsumo);
        Assert.AreEqual(25.0m, ex.CantidadSolicitadaLibras);
        Assert.AreEqual(10.0m, ex.StockDisponibleLibras);
    }

    [TestMethod]
    public void Resultado_DesdeExcepcion_MapeaCodigoEstadoYMensajeHomogeneo()
    {
        // Arrange
        var ex = new CapacidadEstanqueExcedidaException(15000);

        // Act
        var res = Resultado.DesdeExcepcion(ex);

        // Assert
        Assert.IsFalse(res.Exito);
        Assert.AreEqual(400, res.CodigoEstado);
        Assert.AreEqual("RN-01", res.CodigoError);
        Assert.AreEqual(ex.Message, res.Mensaje);
        Assert.AreEqual(1, res.Errores.Count);
    }

    [TestMethod]
    public void ResultadoGenerico_DesdeExcepcion_EntidadNoEncontrada_Mapea404()
    {
        // Arrange
        var ex = new EntidadNoEncontradaException("Estanque", 99);

        // Act
        var res = Resultado<string>.DesdeExcepcion(ex);

        // Assert
        Assert.IsFalse(res.Exito);
        Assert.AreEqual(404, res.CodigoEstado);
        Assert.AreEqual("ERR-404", res.CodigoError);
        Assert.IsNull(res.Datos);
    }
}
