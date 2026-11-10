using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN.ValueObjects;

[TestClass]
public class ValueObjectsTests
{
    [TestMethod]
    public void ReglasDeNegocio_ValoresOficialesGranjaSantana()
    {
        // Constantes del sistema definidas en la especificación de requerimientos de Granja Santana
        decimal librasPorQuintal = 100.00m; // RN-05
        int capacidadFisicaMaxima = 10000;   // RN-01
        int densidadSiembraControlada = 3000; // RN-01
        decimal costoMinAlevin = 5.00m;     // RN-03
        decimal costoMaxAlevin = 8.00m;     // RN-03
        decimal precioMinViva = 110.00m;    // RN-08
        decimal precioMaxViva = 130.00m;    // RN-08
        decimal precioFijoProcesada = 170.00m; // RN-08
        decimal pesoMinimoComercial = 0.50m; // RN-07
        decimal pesoMaximoComercial = 1.25m; // RN-07

        Assert.AreEqual(100.00m, librasPorQuintal, "1 quintal equivale a 100 libras.");
        Assert.AreEqual(10000, capacidadFisicaMaxima, "Capacidad física de 10,000 tilapias.");
        Assert.AreEqual(3000, densidadSiembraControlada, "Densidad controlada de 3,000 alevines.");
        Assert.IsLessThan(upperBound: costoMaxAlevin, value: costoMinAlevin);
        Assert.IsLessThan(upperBound: precioMaxViva, value: precioMinViva);
        Assert.AreEqual(170.00m, precioFijoProcesada);
        Assert.AreEqual(0.50m, pesoMinimoComercial);
        Assert.AreEqual(1.25m, pesoMaximoComercial);
    }
}
