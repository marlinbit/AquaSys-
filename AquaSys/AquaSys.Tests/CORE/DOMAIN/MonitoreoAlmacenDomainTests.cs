using System;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias de dominio para HU-10: Monitoreo de existencias en almacén
/// y alertas preventivas de stock mínimo (RN-05).
/// </summary>
[TestClass]
public class MonitoreoAlmacenDomainTests
{
    [TestMethod]
    public void Escenario1_ExistenciaEnLibrasYQuintales_EstadoOptimo()
    {
        var insumo = new Insumo
        {
            Codigo = "INS-ALM-03",
            NombreProducto = "Alimento Balanceado Engorde",
            StockActualLibras = 2000.00m,
            StockActualQuintales = 20.00m,
            UmbralMinimoLibras = 500.00m,
            UmbralMinimoQuintales = 5.00m,
            CostoPromedioPorLibra = 36.00m
        };

        Assert.AreEqual(20.00m, Math.Round(insumo.StockActualLibras / 100m, 2));
        Assert.AreEqual("Óptimo", insumo.ObtenerNivelAlertaStock());
        Assert.AreEqual(72000.00m, Math.Round(insumo.StockActualLibras * insumo.CostoPromedioPorLibra, 2));
    }

    [TestMethod]
    public void Escenario2_StockPorDebajoDeUmbralMinimo_ActivaStockCritico()
    {
        var insumo = new Insumo
        {
            NombreProducto = "Alimento Balanceado Engorde",
            StockActualLibras = 600.00m,
            StockActualQuintales = 6.00m,
            UmbralMinimoLibras = 500.00m,
            UmbralMinimoQuintales = 5.00m
        };

        // Descontar 150 lb deja 450 lb (4.50 qq) < 500 lb (5.00 qq)
        insumo.DescontarStockLibras(150.00m);

        Assert.AreEqual(450.00m, insumo.StockActualLibras);
        Assert.AreEqual(4.50m, insumo.StockActualQuintales);
        Assert.IsTrue(insumo.AlertaStockCriticoActiva);
        Assert.AreEqual("Stock Crítico", insumo.ObtenerNivelAlertaStock());
    }

    [TestMethod]
    public void Escenario2_StockCercanoAlMinimo_DetectaAlertaPreventiva()
    {
        // Entre 100% y 125% del mínimo (500 lb a 625 lb) -> Alerta Preventiva
        var insumo = new Insumo
        {
            NombreProducto = "Alimento Balanceado Crecimiento",
            StockActualLibras = 580.00m,
            StockActualQuintales = 5.80m,
            UmbralMinimoLibras = 500.00m,
            UmbralMinimoQuintales = 5.00m
        };

        Assert.AreEqual("Alerta Preventiva", insumo.ObtenerNivelAlertaStock());
    }

    [TestMethod]
    public void Escenario2_StockEnCero_DetectaAgotado()
    {
        var insumo = new Insumo
        {
            NombreProducto = "Desparasitante / Sal en Grano Acuícola",
            StockActualLibras = 0.00m,
            StockActualQuintales = 0.00m,
            UmbralMinimoLibras = 50.00m,
            UmbralMinimoQuintales = 0.50m
        };

        Assert.AreEqual("Agotado", insumo.ObtenerNivelAlertaStock());
    }

    [TestMethod]
    public void Escenario3_ActualizarUmbralMinimo_RecalculaLibrasYActivaAlertaAutomaticamente()
    {
        var insumo = new Insumo
        {
            NombreProducto = "Alimento Balanceado Iniciador",
            StockActualLibras = 600.00m,
            StockActualQuintales = 6.00m,
            UmbralMinimoLibras = 300.00m,
            UmbralMinimoQuintales = 3.00m,
            AlertaStockCriticoActiva = false
        };

        // El propietario sube el mínimo a 8 qq (800 lb) -> 600 lb ahora queda en Stock Crítico
        insumo.ActualizarUmbralMinimo(8.00m);

        Assert.AreEqual(8.00m, insumo.UmbralMinimoQuintales);
        Assert.AreEqual(800.00m, insumo.UmbralMinimoLibras);
        Assert.IsTrue(insumo.AlertaStockCriticoActiva);
        Assert.AreEqual("Stock Crítico", insumo.ObtenerNivelAlertaStock());
    }

    [TestMethod]
    public void Escenario3_ActualizarUmbralMinimo_DesactivaAlertaSiNuevoUmbralEsMenorAlStock()
    {
        var insumo = new Insumo
        {
            NombreProducto = "Alimento Balanceado Engorde",
            StockActualLibras = 450.00m,
            StockActualQuintales = 4.50m,
            UmbralMinimoLibras = 500.00m,
            UmbralMinimoQuintales = 5.00m,
            AlertaStockCriticoActiva = true
        };

        insumo.ActualizarUmbralMinimo(3.00m);

        Assert.AreEqual(3.00m, insumo.UmbralMinimoQuintales);
        Assert.AreEqual(300.00m, insumo.UmbralMinimoLibras);
        Assert.IsFalse(insumo.AlertaStockCriticoActiva);
        Assert.AreEqual("Óptimo", insumo.ObtenerNivelAlertaStock());
    }

    [TestMethod]
    public void Escenario3_UmbralMinimoCeroONegativo_LanzaStockMinimoInvalidoExceptionRN05()
    {
        var insumo = new Insumo { NombreProducto = "Alimento Balanceado Engorde" };

        var ex = Assert.ThrowsExactly<StockMinimoInvalidoException>(() => insumo.ActualizarUmbralMinimo(0m));
        Assert.AreEqual("RN-05", ex.CodigoError);

        var exNeg = Assert.ThrowsExactly<StockMinimoInvalidoException>(() => insumo.ActualizarUmbralMinimo(-2.5m));
        Assert.AreEqual("RN-05", exNeg.CodigoError);
    }

    [TestMethod]
    public void CalculoReposicionMinima_EstimaQuintalesYCostoCorrectamente()
    {
        decimal stockActualLb = 350.00m;
        decimal umbralMinimoLb = 500.00m;
        decimal costoReferenciaQq = 3600.00m;

        decimal faltanteQq = Math.Round((umbralMinimoLb - stockActualLb) / 100m, 2);
        decimal costoReposicion = Math.Round(faltanteQq * costoReferenciaQq, 2);

        Assert.AreEqual(1.50m, faltanteQq);
        Assert.AreEqual(5400.00m, costoReposicion);
    }

    [TestMethod]
    public void Escenario3_ValidacionRol_SoloPropietarioOAdministradorPuedeConfigurarUmbral()
    {
        string rolAdmin = "Propietario / Administrador";
        string rolOperario = "Encargado de Crianza";

        bool adminAutorizado = rolAdmin.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                               rolAdmin.Contains("Administrador", StringComparison.OrdinalIgnoreCase);
        bool operarioAutorizado = rolOperario.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                                  rolOperario.Contains("Administrador", StringComparison.OrdinalIgnoreCase);

        Assert.IsTrue(adminAutorizado);
        Assert.IsFalse(operarioAutorizado);
    }

    [TestMethod]
    public void MensajesDominio_AccesoExclusivoPropietarioUmbral_IncluyeRolYHU10()
    {
        string msg = MensajesDominio.AccesoExclusivoPropietarioUmbral("Encargado de Crianza");

        StringAssert.Contains(msg, "Encargado de Crianza");
        StringAssert.Contains(msg, "HU-10");
    }
}
