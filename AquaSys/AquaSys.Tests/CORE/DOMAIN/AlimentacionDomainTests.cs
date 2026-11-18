using System;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class AlimentacionDomainTests
{
    [TestMethod]
    public void Alimentacion_Escenario1_DescuentoEnTiempoReal_DescuentaStockEnLibrasYQuintales()
    {
        // Arrange (HU-03 / Escenario 1 / RN-05: 1 qq = 100 lb)
        const decimal factorConversion = 100.00m;
        var insumo = new Insumo
        {
            Id = 1,
            Codigo = "INS-ALM-02",
            NombreProducto = "Alimento Crecimiento",
            Categoria = "Alimento Balanceado",
            EtapaAlimento = "Crecimiento",
            StockActualLibras = 400.00m,
            StockActualQuintales = 4.00m,
            UmbralMinimoLibras = 300.00m,
            UmbralMinimoQuintales = 3.00m,
            CostoPromedioPorLibra = 36.00m
        };

        var lote = new Lote
        {
            Id = 1,
            CodigoLote = "LOT-EST01-202611",
            EstanqueId = 1,
            FechaSiembra = DateTime.Today.AddDays(-30),
            EstadoLote = "En cría",
            ConsumoAcumuladoAlimentoLibras = 50.00m,
            CostoAcumuladoAlimento = 1800.00m
        };

        decimal racionLibras = 5.00m; // Días 22 a 59: 5 lb por toma
        decimal costoImputado = Math.Round(racionLibras * insumo.CostoPromedioPorLibra, 2); // 5 * 36 = 180

        // Act
        insumo.DescontarStockLibras(racionLibras, factorConversion);
        lote.AcumularConsumoAlimento(racionLibras, costoImputado);

        // Assert
        Assert.AreEqual(395.00m, insumo.StockActualLibras, "El stock en libras debe reducirse exactamente en 5.00 lb (400 - 5 = 395).");
        Assert.AreEqual(3.95m, insumo.StockActualQuintales, "El stock en quintales debe actualizarse a 3.95 qq (395 lb / 100).");
        Assert.IsFalse(insumo.AlertaStockCriticoActiva, "No debe estar en stock crítico porque 395 lb > 300 lb.");
        Assert.AreEqual(55.00m, lote.ConsumoAcumuladoAlimentoLibras, "El acumulado del lote debe sumar 55.00 lb (50 + 5).");
        Assert.AreEqual(1980.00m, lote.CostoAcumuladoAlimento, "El costo acumulado de alimento debe ser RD$1,980.00 (1800 + 180).");
    }

    [TestMethod]
    public void Alimentacion_Escenario2_ExistenciasInsuficientes_BloqueaOperacionYNoNegatividad()
    {
        // Arrange (HU-03 / Escenario 2: 10 lb en bodega vs 20 lb requeridas)
        var insumo = new Insumo
        {
            Id = 3,
            Codigo = "INS-ALM-03",
            NombreProducto = "Alimento Balanceado Engorde",
            Categoria = "Alimento Balanceado",
            EtapaAlimento = "Engorde",
            StockActualLibras = 10.00m,
            StockActualQuintales = 0.10m,
            UmbralMinimoLibras = 500.00m
        };

        decimal racionRequerida = 20.00m;

        // Act & Assert
        Assert.IsFalse(insumo.TieneStockSuficiente(racionRequerida), "El método TieneStockSuficiente debe retornar false ante stock insuficiente.");

        bool excepcionLanzada = false;
        string mensajeExcepcion = string.Empty;
        try
        {
            insumo.DescontarStockLibras(racionRequerida);
        }
        catch (InvalidOperationException ex)
        {
            excepcionLanzada = true;
            mensajeExcepcion = ex.Message;
        }

        Assert.IsTrue(excepcionLanzada, "Debe lanzar InvalidOperationException ante existencias insuficientes.");
        StringAssert.Contains(mensajeExcepcion, "Existencias insuficientes en bodega");
        Assert.AreEqual(10.00m, insumo.StockActualLibras, "El stock en bodega debe permanecer inalterado sin valores negativos.");
    }

    [TestMethod]
    public void Alimentacion_Escenario3_MedidaDosificadaVasito_ConvierteALibrasExactas()
    {
        // Arrange (HU-03 / Escenario 3: Equivalente en libras del vasito en etapa inicial)
        decimal equivalenteVasito = 0.08m; // RD$ / vasito según ConfiguracionGranja
        decimal vasitosSemana1 = 10.00m;
        decimal vasitosSemana2 = 19.00m;

        // Act
        decimal librasSemana1 = Math.Round(vasitosSemana1 * equivalenteVasito, 2);
        decimal librasSemana2 = Math.Round(vasitosSemana2 * equivalenteVasito, 2);

        // Assert: Precisión decimal exacta sin desviación
        Assert.AreEqual(0.80m, librasSemana1, "10 vasitos a 0.08 lb deben ser exactamente 0.80 lb.");
        Assert.AreEqual(1.52m, librasSemana2, "19 vasitos a 0.08 lb deben ser exactamente 1.52 lb.");
    }

    [TestMethod]
    public void Alimentacion_RN04_PautasEscalonadasPorEdad_DeterminaEtapaYRacionCorrecta()
    {
        // Arrange & Act (RN-04)
        // Semana 1 (Días 1 a 7): Iniciador con vasito, ración 0.75 lb
        var pautaS1 = PautaDosificacionEtapa.DeterminarPautaSegunEdad(5);
        Assert.AreEqual("Semana 1 (Etapa inicial)", pautaS1.Etapa);
        Assert.AreEqual("Iniciador", pautaS1.TipoAlimentoRequerido);
        Assert.AreEqual(0.75m, pautaS1.RacionSugerida);
        Assert.IsTrue(pautaS1.AplicaVasito);

        // Semana 2 (Días 8 a 14): Iniciador con vasito, ración 1.50 lb
        var pautaS2 = PautaDosificacionEtapa.DeterminarPautaSegunEdad(10);
        Assert.AreEqual("Semana 2 (Etapa inicial)", pautaS2.Etapa);
        Assert.AreEqual("Iniciador", pautaS2.TipoAlimentoRequerido);
        Assert.AreEqual(1.50m, pautaS2.RacionSugerida);
        Assert.IsTrue(pautaS2.AplicaVasito);

        // Transición Crecimiento (Días 22 a 59): 5.00 lb por estanque
        var pautaCrecimiento = PautaDosificacionEtapa.DeterminarPautaSegunEdad(35);
        Assert.AreEqual("Transición Crecimiento (Días 22-59)", pautaCrecimiento.Etapa);
        Assert.AreEqual("Crecimiento", pautaCrecimiento.TipoAlimentoRequerido);
        Assert.AreEqual(5.00m, pautaCrecimiento.RacionSugerida);
        Assert.IsFalse(pautaCrecimiento.AplicaVasito);

        // Régimen intensivo engorde (60+ días): 20.00 a 25.00 lb por toma
        var pautaEngorde = PautaDosificacionEtapa.DeterminarPautaSegunEdad(75);
        Assert.AreEqual("Régimen Intensivo Engorde (Día 60+)", pautaEngorde.Etapa);
        Assert.AreEqual("Engorde", pautaEngorde.TipoAlimentoRequerido);
        Assert.AreEqual(20.00m, pautaEngorde.RacionSugerida);
        Assert.IsFalse(pautaEngorde.AplicaVasito);
    }

    [TestMethod]
    public void Alimentacion_PrecisionDecimal_SoportaFraccionesExactasSinDesviacion()
    {
        // Arrange (RNF-04 / RNF-05)
        decimal racion1 = 0.75m;
        decimal racion2 = 1.50m;
        decimal racion3 = 5.00m;
        decimal costoPorLibra = 36.00m;

        // Act
        decimal costo1 = Math.Round(racion1 * costoPorLibra, 2);
        decimal costo2 = Math.Round(racion2 * costoPorLibra, 2);
        decimal costo3 = Math.Round(racion3 * costoPorLibra, 2);

        // Assert: 0.75 * 36 = 27.00 | 1.50 * 36 = 54.00 | 5.00 * 36 = 180.00
        Assert.AreEqual(27.00m, costo1);
        Assert.AreEqual(54.00m, costo2);
        Assert.AreEqual(180.00m, costo3);
    }

    [TestMethod]
    public void Alimentacion_CalculoDiasEdadLote_DiaInicioEsUno()
    {
        // Arrange
        var lote = new Lote
        {
            FechaSiembra = new DateTime(2026, 11, 1)
        };

        // Act
        int dia1 = lote.CalcularDiasEdad(new DateTime(2026, 11, 1));
        int dia7 = lote.CalcularDiasEdad(new DateTime(2026, 11, 7));
        int dia22 = lote.CalcularDiasEdad(new DateTime(2026, 11, 22));

        // Assert
        Assert.AreEqual(1, dia1, "El mismo día de siembra debe contar como día 1.");
        Assert.AreEqual(7, dia7, "A los 6 días transcurridos debe ser día 7.");
        Assert.AreEqual(22, dia22, "El 22 de noviembre debe ser día 22 del ciclo.");
    }

    [TestMethod]
    public void Alimentacion_AnulacionRacion_ReintegraStockYDescuentaLote()
    {
        // Arrange: Una ración previa de 5.00 lb descontó stock
        var insumo = new Insumo
        {
            StockActualLibras = 395.00m,
            StockActualQuintales = 3.95m,
            UmbralMinimoLibras = 300.00m,
            CostoPromedioPorLibra = 36.00m
        };

        var lote = new Lote
        {
            ConsumoAcumuladoAlimentoLibras = 55.00m,
            CostoAcumuladoAlimento = 1980.00m
        };

        decimal racionAEliminar = 5.00m;
        decimal costoAEliminar = 180.00m;

        // Act: Revertir la ración eliminada
        insumo.StockActualLibras += racionAEliminar;
        insumo.StockActualQuintales = Math.Round(insumo.StockActualLibras / 100.00m, 2);
        lote.ConsumoAcumuladoAlimentoLibras = Math.Max(0.00m, lote.ConsumoAcumuladoAlimentoLibras - racionAEliminar);
        lote.CostoAcumuladoAlimento = Math.Max(0.00m, lote.CostoAcumuladoAlimento - costoAEliminar);

        // Assert
        Assert.AreEqual(400.00m, insumo.StockActualLibras, "El stock debe regresar a 400.00 lb.");
        Assert.AreEqual(4.00m, insumo.StockActualQuintales, "El stock en quintales debe regresar a 4.00 qq.");
        Assert.AreEqual(50.00m, lote.ConsumoAcumuladoAlimentoLibras, "El consumo acumulado del lote debe restar los 5.00 lb.");
        Assert.AreEqual(1800.00m, lote.CostoAcumuladoAlimento, "El costo acumulado de alimento debe restar RD$180.00.");
    }

    [TestMethod]
    public void Alimentacion_ModificacionRacion_AjustaDiferenciaInventarioYLote()
    {
        // Arrange: Se registró erróneamente 10.00 lb en vez de 2.00 lb
        var insumo = new Insumo
        {
            StockActualLibras = 290.00m,
            CostoPromedioPorLibra = 36.00m
        };

        var lote = new Lote
        {
            ConsumoAcumuladoAlimentoLibras = 20.00m,
            CostoAcumuladoAlimento = 720.00m
        };

        decimal viejasLibras = 10.00m;
        decimal nuevasLibras = 2.00m;
        decimal diferenciaLibras = nuevasLibras - viejasLibras; // -8.00 lb (devolución a bodega)

        // Act
        insumo.StockActualLibras += Math.Abs(diferenciaLibras); // devuelve 8 lb
        lote.ConsumoAcumuladoAlimentoLibras += diferenciaLibras; // resta 8 lb
        lote.CostoAcumuladoAlimento += Math.Round(diferenciaLibras * insumo.CostoPromedioPorLibra, 2); // resta 288.00

        // Assert
        Assert.AreEqual(298.00m, insumo.StockActualLibras, "Bodega debe recuperar las 8 lb sobrantes (290 + 8 = 298).");
        Assert.AreEqual(12.00m, lote.ConsumoAcumuladoAlimentoLibras, "El lote debe registrar solo 12 lb en vez de 20 lb.");
        Assert.AreEqual(432.00m, lote.CostoAcumuladoAlimento, "El costo acumulado debe quedar en RD$432.00 (720 - 288).");
    }
}
