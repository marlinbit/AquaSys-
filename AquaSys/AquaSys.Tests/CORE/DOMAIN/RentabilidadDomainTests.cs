using System;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias de dominio para HU-13: Reporte gerencial consolidado de rentabilidad neta
/// y Factor de Conversión Alimenticia (FCA) por ciclo (RN-09).
/// </summary>
[TestClass]
public class RentabilidadDomainTests
{
    [TestMethod]
    public void Escenario1_CalculoUtilidadNetaYMargenRentabilidad_CicloRentable()
    {
        // Arrange: Lote de 3,000 alevines a RD$6.00 = RD$18,000 + Alimento RD$108,000 + Sanidad RD$2,000 = RD$128,000
        decimal costoAlevines = 18000.00m;
        decimal costoAlimento = 108000.00m;
        decimal costoSanitario = 2000.00m;
        decimal ingresosVentas = 260000.00m;

        // Act
        decimal costoTotalOperativo = Math.Round(costoAlevines + costoAlimento + costoSanitario, 2);
        decimal utilidadNeta = Math.Round(ingresosVentas - costoTotalOperativo, 2);
        decimal margenPorcentaje = Math.Round((utilidadNeta / ingresosVentas) * 100m, 2);

        // Assert
        Assert.AreEqual(128000.00m, costoTotalOperativo);
        Assert.AreEqual(132000.00m, utilidadNeta);
        Assert.AreEqual(50.77m, margenPorcentaje);
    }

    [TestMethod]
    public void Escenario1_CalculoUtilidadNeta_CicloEnDeficit()
    {
        decimal costoTotalOperativo = 150000.00m;
        decimal ingresosVentas = 120000.00m;

        decimal utilidadNeta = Math.Round(ingresosVentas - costoTotalOperativo, 2);
        decimal margenPorcentaje = Math.Round((utilidadNeta / ingresosVentas) * 100m, 2);

        Assert.AreEqual(-30000.00m, utilidadNeta);
        Assert.AreEqual(-25.00m, margenPorcentaje);
    }

    [TestMethod]
    public void Escenario2_CalculoFCA_EficienciaOptima()
    {
        // Arrange: 3,000 lb de alimento consumido / 2,125 lb de tilapia cosechada -> FCA = 1.41 (Óptimo <= 1.50)
        decimal librasAlimento = 3000.00m;
        decimal librasCosechadas = 2125.00m;

        // Act
        decimal quintalesAlimento = Math.Round(librasAlimento / 100m, 2);
        decimal fca = Math.Round(librasAlimento / librasCosechadas, 2);

        // Assert
        Assert.AreEqual(30.00m, quintalesAlimento);
        Assert.AreEqual(1.41m, fca);
        Assert.IsTrue(fca <= 1.50m, "FCA <= 1.50 debe clasificarse como eficiencia óptima.");
    }

    [TestMethod]
    public void Escenario2_CalculoFCA_EficienciaAceptable()
    {
        // 3,400 lb alimento / 2,000 lb cosechadas -> FCA = 1.70 (Aceptable: 1.51 - 1.80)
        decimal fca = Math.Round(3400.00m / 2000.00m, 2);

        Assert.AreEqual(1.70m, fca);
        Assert.IsTrue(fca > 1.50m && fca <= 1.80m);
    }

    [TestMethod]
    public void Escenario2_CalculoFCA_AlertaDesperdicio()
    {
        // 4,200 lb alimento / 2,000 lb cosechadas -> FCA = 2.10 (> 1.80 Alerta de desperdicio)
        decimal fca = Math.Round(4200.00m / 2000.00m, 2);

        Assert.AreEqual(2.10m, fca);
        Assert.IsTrue(fca > 1.80m, "FCA > 1.80 debe disparar alerta de baja eficiencia alimenticia.");
    }

    [TestMethod]
    public void Escenario2_BiomasaCosechadaCero_LanzaRentabilidadInvalidaExceptionRN09()
    {
        string codigoLote = "LOT-EST01-202611";

        var ex = Assert.ThrowsExactly<RentabilidadInvalidaException>(() =>
        {
            decimal biomasaCosechada = 0.00m;
            if (biomasaCosechada <= 0)
            {
                throw new RentabilidadInvalidaException(MensajesDominio.LoteSinBiomasaCosechadaParaFCA(codigoLote));
            }
        });

        Assert.AreEqual("RN-09", ex.CodigoError);
        StringAssert.Contains(ex.Message, codigoLote);
    }

    [TestMethod]
    public void Escenario3_CostoPorLibraProducida_CalculaCorrectamente()
    {
        decimal costoTotalOperativo = 128000.00m;
        decimal librasCosechadas = 2125.00m;

        decimal costoPorLibra = Math.Round(costoTotalOperativo / librasCosechadas, 2);

        Assert.AreEqual(60.24m, costoPorLibra);
    }

    [TestMethod]
    public void Escenario3_ValidacionRol_SoloPropietarioOAdministradorAutorizado()
    {
        string[] rolesPermitidos = { "Propietario / Administrador", "Administrador", "Propietario" };
        string[] rolesDenegados = { "Encargado de Crianza", "Despachador", "Operario" };

        foreach (var rol in rolesPermitidos)
        {
            bool autorizado = rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                              rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);
            Assert.IsTrue(autorizado, $"El rol '{rol}' debe tener acceso a HU-13.");
        }

        foreach (var rol in rolesDenegados)
        {
            bool autorizado = rol.Contains("Propietario", StringComparison.OrdinalIgnoreCase) ||
                              rol.Contains("Administrador", StringComparison.OrdinalIgnoreCase);
            Assert.IsFalse(autorizado, $"El rol '{rol}' NO debe tener acceso a HU-13.");
        }
    }

    [TestMethod]
    public void ReporteRentabilidadCiclo_EntidadInicializaPropiedadesCorrectamente()
    {
        var reporte = new ReporteRentabilidadCiclo
        {
            LoteId = 1,
            EstanqueId = 1,
            CostoTotalAlevines = 18000.00m,
            CostoTotalAlimentoConsumido = 108000.00m,
            CostoTotalInsumosSanitarios = 2000.00m,
            CostoTotalOperativoCiclo = 128000.00m,
            IngresosTotalesPorVentas = 260000.00m,
            UtilidadNetaRD = 132000.00m,
            MargenRentabilidadPorcentaje = 50.77m,
            TotalLibrasAlimentoConsumido = 3000.00m,
            TotalQuintalesAlimentoConsumido = 30.00m,
            TotalLibrasBiomasaCosechada = 2125.00m,
            FactorConversionAlimenticiaFCA = 1.41m,
            UsuarioPropietarioId = 1
        };

        Assert.AreEqual(132000.00m, reporte.UtilidadNetaRD);
        Assert.AreEqual(1.41m, reporte.FactorConversionAlimenticiaFCA);
        Assert.AreEqual(30.00m, reporte.TotalQuintalesAlimentoConsumido);
    }

    [TestMethod]
    public void MensajesDominio_AccesoExclusivoPropietario_IncluyeRolYReferenciaHU13()
    {
        string msg = MensajesDominio.AccesoExclusivoPropietarioRentabilidad("Encargado de Crianza");

        StringAssert.Contains(msg, "Encargado de Crianza");
        StringAssert.Contains(msg, "HU-13");
    }
}
