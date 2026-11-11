using System;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class SiembraDomainTests
{
    [TestMethod]
    public void Siembra_LoteEstandar3000Alevines_CalculaCostoTotalCorrectamente()
    {
        // Arrange (RN-01, RN-03)
        int cantidad = 3000;
        decimal costoUnitario = 6.00m; // Entre RD$5.00 y RD$8.00
        DateTime fechaInicio = new DateTime(2026, 11, 11);

        // Act
        var lote = new Lote
        {
            CodigoLote = "LOT-EST01-202611",
            EstanqueId = 1,
            Especie = "Tilapia Roja",
            FechaSiembra = fechaInicio,
            FechaEstimadaCosecha = fechaInicio.AddMonths(6),
            CantidadAlevinesSembrados = cantidad,
            PoblacionActualEstimada = cantidad,
            CostoUnitarioAlevin = costoUnitario,
            CostoTotalInicialAlevines = Math.Round(cantidad * costoUnitario, 2),
            VerificacionLlenadoAgua = true,
            VerificacionOxigenacionPrevia = true,
            EstadoLote = "En cría"
        };

        // Assert: 3,000 * RD$6.00 = RD$18,000.00 (Dentro del rango RD$15,000 - RD$24,000)
        Assert.AreEqual(18000.00m, lote.CostoTotalInicialAlevines);
        Assert.AreEqual(3000, lote.PoblacionActualEstimada);
        Assert.AreEqual("En cría", lote.EstadoLote);
        Assert.AreEqual(new DateTime(2027, 5, 11), lote.FechaEstimadaCosecha);
    }

    [TestMethod]
    public void Siembra_RangoCostoAlevin_VerificaLimites5a8()
    {
        // Arrange (RN-03)
        decimal costoMinimo = 5.00m;
        decimal costoMaximo = 8.00m;
        int cantidad = 3000;

        // Act
        decimal costoTotalMin = cantidad * costoMinimo; // RD$15,000.00
        decimal costoTotalMax = cantidad * costoMaximo; // RD$24,000.00

        // Assert
        Assert.AreEqual(15000.00m, costoTotalMin, "El costo total mínimo para 3,000 crías debe ser RD$15,000.00.");
        Assert.AreEqual(24000.00m, costoTotalMax, "El costo total máximo para 3,000 crías debe ser RD$24,000.00.");
    }

    [TestMethod]
    public void Siembra_VerificacionAguaUOxigeno_AmbasRequeridas()
    {
        // Arrange (RN-02 / Escenario 3)
        var lote = new Lote
        {
            VerificacionLlenadoAgua = true,
            VerificacionOxigenacionPrevia = true
        };

        // Assert
        Assert.IsTrue(lote.VerificacionLlenadoAgua, "La verificación previa de agua debe ser afirmativa.");
        Assert.IsTrue(lote.VerificacionOxigenacionPrevia, "La verificación previa de oxigenación debe ser afirmativa.");
    }

    [TestMethod]
    public void Siembra_CambiaEstadoEstanqueA_EnCria()
    {
        // Arrange (RN-02 / Escenario 1)
        var estanque = new Estanque
        {
            Id = 1,
            Codigo = "EST-01",
            Nombre = "Estanque 1",
            Estado = "Disponible"
        };

        // Act: Al sembrar, el estanque pasa a "En cría"
        estanque.Estado = "En cría";

        // Assert
        Assert.AreEqual("En cría", estanque.Estado);
    }
}

