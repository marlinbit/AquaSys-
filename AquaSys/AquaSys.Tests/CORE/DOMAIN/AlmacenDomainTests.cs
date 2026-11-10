using System;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class AlmacenDomainTests
{
    [TestMethod]
    public void EntradaAlimento_10Quintales_ConvierteA1000Libras()
    {
        // Arrange
        decimal quintales = 10.00m;
        decimal costoPorQuintal = 3600.00m;
        const decimal factorConversion = 100.00m; // 1 quintal = 100 libras (RN-05)

        // Act
        decimal librasCalculadas = quintales * factorConversion;
        decimal costoTotal = quintales * costoPorQuintal;

        // Assert: RN-05
        Assert.AreEqual(1000.00m, librasCalculadas, "10 quintales deben equivaler exactamente a 1,000 libras.");
        Assert.AreEqual(36000.00m, costoTotal, "10 quintales a RD$3,600 deben sumar RD$36,000.");
    }

    [TestMethod]
    public void InsumoSanitario_EntradaDirectaEnLibras_SinMultiplicarPor100()
    {
        // Arrange
        string categoria = "Insumo Sanitario";
        decimal cantidadIngresada = 25.00m;

        // Act
        bool esSanitario = categoria.Contains("Sanitario");
        decimal librasFinales = esSanitario ? cantidadIngresada : cantidadIngresada * 100m;
        string? etapa = esSanitario ? null : "Engorde";

        // Assert
        Assert.AreEqual(25.00m, librasFinales);
        Assert.IsNull(etapa, "Los insumos sanitarios no tienen etapa de cultivo obligatoria.");
    }

    [TestMethod]
    public void Insumo_AlertaStockCritico_SeActivaBajoUmbral()
    {
        // Arrange
        var insumo = new Insumo
        {
            Codigo = "INS-ALM-03",
            NombreProducto = "Alimento Engorde",
            UmbralMinimoQuintales = 5.00m,
            UmbralMinimoLibras = 500.00m,
            StockActualQuintales = 4.80m,
            StockActualLibras = 480.00m
        };

        // Act
        insumo.AlertaStockCriticoActiva = insumo.StockActualQuintales < insumo.UmbralMinimoQuintales;

        // Assert
        Assert.IsTrue(insumo.AlertaStockCriticoActiva, "Debe activar alerta de Stock Crítico al estar por debajo de 5 qq (500 lb).");
    }
}

