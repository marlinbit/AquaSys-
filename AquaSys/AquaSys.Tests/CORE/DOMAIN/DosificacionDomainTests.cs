using System;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para HU-04 y RN-04:
/// Consulta de guía de dosificación sugerida según la edad y etapa del lote.
/// </summary>
[TestClass]
public class DosificacionDomainTests
{
    [TestMethod]
    public void PautaDosificacion_Semana1_Sugiere075LibrasIniciadorConVasito()
    {
        // Arrange (Días 1 a 7 de sembrado - HU-04 Escenario 1)
        int diasEdad = 5;

        // Act
        var (etapa, tipoAlimento, racion, aplicaVasito) = PautaDosificacionEtapa.DeterminarPautaSegunEdad(diasEdad);

        // Assert
        Assert.IsTrue(etapa.Contains("Semana 1", StringComparison.OrdinalIgnoreCase), "Debe identificar la Semana 1.");
        Assert.AreEqual("Iniciador", tipoAlimento, "El tipo de alimento requerido debe ser Iniciador.");
        Assert.AreEqual(0.75m, racion, "La ración en la semana 1 debe ser exactamente 0.75 lb.");
        Assert.IsTrue(aplicaVasito, "En la etapa inicial se debe aplicar la medida dosificada (vasito).");
    }

    [TestMethod]
    public void PautaDosificacion_Semana2_Sugiere150LibrasIniciadorConVasito()
    {
        // Arrange (Días 8 a 14 de sembrado - HU-04 Escenario 1)
        int diasEdad = 10;

        // Act
        var (etapa, tipoAlimento, racion, aplicaVasito) = PautaDosificacionEtapa.DeterminarPautaSegunEdad(diasEdad);

        // Assert
        Assert.IsTrue(etapa.Contains("Semana 2", StringComparison.OrdinalIgnoreCase), "Debe identificar la Semana 2.");
        Assert.AreEqual("Iniciador", tipoAlimento, "El tipo de alimento requerido debe ser Iniciador.");
        Assert.AreEqual(1.50m, racion, "La ración en la semana 2 debe ser exactamente 1.50 lb.");
        Assert.IsTrue(aplicaVasito, "En la semana 2 se mantiene la medida dosificada (vasito).");
    }

    [TestMethod]
    public void PautaDosificacion_Dia22_CambioA5LibrasCrecimiento()
    {
        // Arrange (Día 22 desde la siembra - HU-04 Escenario 2)
        int diasEdad = 22;

        // Act
        var (etapa, tipoAlimento, racion, aplicaVasito) = PautaDosificacionEtapa.DeterminarPautaSegunEdad(diasEdad);

        // Assert
        Assert.IsTrue(etapa.Contains("Crecimiento", StringComparison.OrdinalIgnoreCase), "A partir del día 22 pasa a Crecimiento.");
        Assert.AreEqual("Crecimiento", tipoAlimento, "El tipo de alimento debe ser Crecimiento.");
        Assert.AreEqual(5.00m, racion, "Al día 22 la ración cambia a la pauta de 5.00 lb por estanque.");
        Assert.IsFalse(aplicaVasito, "Desde el día 22 ya no se utiliza vasito sino pesaje directo.");
    }

    [TestMethod]
    public void PautaDosificacion_Dia60OMas_RegimenIntensivoEngorde()
    {
        // Arrange (Día 60 en adelante - HU-04 Escenario 3)
        int diasEdad = 65;

        // Act
        var (etapa, tipoAlimento, racion, aplicaVasito) = PautaDosificacionEtapa.DeterminarPautaSegunEdad(diasEdad);

        // Assert
        Assert.IsTrue(etapa.Contains("Engorde", StringComparison.OrdinalIgnoreCase), "A partir de los 2 meses entra en Engorde intensivo.");
        Assert.AreEqual("Engorde", tipoAlimento, "El alimento debe ser de Engorde.");
        Assert.AreEqual(20.00m, racion, "La ración base sugerida para engorde es de 20.00 lb (rango 20 a 25 lb).");
        Assert.IsFalse(aplicaVasito, "En régimen intensivo se suministran raciones pesadas en libras.");
    }

    [TestMethod]
    public void DosificacionInvalidaException_PoseeCodigoRN04YMensajeHomogeneo()
    {
        // Arrange & Act
        var ex = new DosificacionInvalidaException(MensajesDominio.DosificacionInvalida(22, "Horario fuera de rango"), 22, 5.0m);

        // Assert
        Assert.AreEqual("RN-04", ex.CodigoError, "Debe mapear a la regla RN-04.");
        Assert.AreEqual(22, ex.DiasEdadLote);
        Assert.AreEqual(5.0m, ex.RacionLibras);
        Assert.IsTrue(ex.Message.Contains("RN-04"), "El mensaje homogéneo debe contener la regla identificadora.");
    }
}
