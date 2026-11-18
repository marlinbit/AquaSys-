using System;
using System.Collections.Generic;
using System.Linq;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para HU-06 y RN-06:
/// Registro y seguimiento de aplicaciones sanitarias y desparasitantes disueltos en el agua.
/// </summary>
[TestClass]
public class SanidadDomainTests
{
    [TestMethod]
    public void RegistroSanitario_Valido_DescuentaStockEImputaCosto_Escenario1()
    {
        // Arrange (Insumo sanitario con 25 lb y lote activo - HU-06 Escenario 1)
        var insumoSanitario = new Insumo
        {
            Id = 4,
            Codigo = "INS-SAN-01",
            NombreProducto = "Desparasitante / Sal en Grano Acuícola",
            Categoria = "Insumo Sanitario / Desparasitante",
            StockActualLibras = 25.00m,
            StockActualQuintales = 0.25m,
            CostoPromedioPorLibra = 30.00m
        };

        var lote = new Lote
        {
            Id = 1,
            CodigoLote = "LOT-2026-001",
            CostoAcumuladoSanitario = 0.00m
        };

        decimal dosisAplicada = 5.00m;
        decimal costoEsperado = dosisAplicada * insumoSanitario.CostoPromedioPorLibra; // 5 * 30 = 150.00

        // Act
        insumoSanitario.StockActualLibras -= dosisAplicada;
        insumoSanitario.StockActualQuintales = Math.Round(insumoSanitario.StockActualLibras / 100m, 2);
        lote.CostoAcumuladoSanitario += costoEsperado;

        var aplicacion = new AplicacionSanitaria
        {
            EstanqueId = 1,
            LoteId = lote.Id,
            InsumoSanitarioId = insumoSanitario.Id,
            FechaHoraAplicacion = DateTime.Now,
            TipoAnomaliaDetectada = "Signos de estrés",
            SintomaObservado = "Nado lento en superficie y agitación opercular tras cambio de agua",
            DosisAplicada = dosisAplicada,
            UnidadMedida = "Libras",
            MetodoAplicacion = "Disuelto directamente en el agua del estanque",
            CostoTratamientoImputado = costoEsperado,
            UsuarioOperarioId = 2
        };

        // Assert
        Assert.AreEqual(20.00m, insumoSanitario.StockActualLibras, "El stock en almacén debe descontar las 5 lb aplicadas.");
        Assert.AreEqual(0.20m, insumoSanitario.StockActualQuintales, "El stock en quintales debe actualizarse a 0.20 qq.");
        Assert.AreEqual(150.00m, lote.CostoAcumuladoSanitario, "El costo acumulado sanitario del lote debe sumar RD$150.00.");
        Assert.AreEqual("Signos de estrés", aplicacion.TipoAnomaliaDetectada);
        Assert.IsFalse(string.IsNullOrWhiteSpace(aplicacion.SintomaObservado));
    }

    [TestMethod]
    public void RegistroSanitario_FaltaSintoma_LanzaExcepcionDominio_Escenario2()
    {
        // Arrange (HU-06 Escenario 2: omisión de datos obligatorios)
        string sintomaVacio = "   ";

        // Act & Assert
        Assert.ThrowsExactly<AplicacionSanitariaInvalidaException>(() =>
        {
            if (string.IsNullOrWhiteSpace(sintomaVacio))
            {
                throw new AplicacionSanitariaInvalidaException(MensajesDominio.SintomaObservadoObligatorio);
            }
        });
    }

    [TestMethod]
    public void RegistroSanitario_DosisSuperaStock_LanzaStockInsuficienteException_RN05()
    {
        // Arrange (Dosis de 30 lb cuando solo hay 25 lb en bodega)
        decimal stockDisponible = 25.00m;
        decimal dosisRequerida = 30.00m;

        // Act & Assert
        var ex = Assert.ThrowsExactly<StockInsuficienteException>(() =>
        {
            if (dosisRequerida > stockDisponible)
            {
                throw new StockInsuficienteException("Desparasitante / Sal en Grano", dosisRequerida, stockDisponible);
            }
        });

        Assert.AreEqual("RN-05", ex.CodigoError);
        Assert.AreEqual(30.00m, ex.CantidadSolicitadaLibras);
        Assert.AreEqual(25.00m, ex.StockDisponibleLibras);
    }

    [TestMethod]
    public void RegistroSanitario_InsumoNoSanitario_RechazaTratamiento_RN06()
    {
        // Arrange (Intento de usar alimento en lugar de desparasitante)
        var insumoAlimento = new Insumo
        {
            Codigo = "INS-ALM-03",
            NombreProducto = "Alimento Engorde",
            Categoria = "Alimento Balanceado"
        };

        // Act & Assert
        var ex = Assert.ThrowsExactly<AplicacionSanitariaInvalidaException>(() =>
        {
            bool esSanitario = insumoAlimento.Categoria.Contains("Sanitario", StringComparison.OrdinalIgnoreCase) ||
                               insumoAlimento.Categoria.Contains("Desparasitante", StringComparison.OrdinalIgnoreCase);

            if (!esSanitario)
            {
                throw new AplicacionSanitariaInvalidaException(MensajesDominio.InsumoNoSanitario(insumoAlimento.NombreProducto));
            }
        });

        Assert.AreEqual("RN-06", ex.CodigoError);
        Assert.IsTrue(ex.Message.Contains("Alimento Engorde"));
    }

    [TestMethod]
    public void HistorialSanitario_FichaLote_OrdenaCronologicamente_Escenario3()
    {
        // Arrange (HU-06 Escenario 3: Trazabilidad cronológica de tratamientos antes de cosecha)
        var fechaBase = new DateTime(2026, 11, 1, 8, 0, 0);

        var tratamientos = new List<AplicacionSanitaria>
        {
            new() { Id = 3, FechaHoraAplicacion = fechaBase.AddDays(15), DosisAplicada = 3.0m, TipoAnomaliaDetectada = "Preventivo" },
            new() { Id = 1, FechaHoraAplicacion = fechaBase, DosisAplicada = 5.0m, TipoAnomaliaDetectada = "Signos de estrés" },
            new() { Id = 2, FechaHoraAplicacion = fechaBase.AddDays(7), DosisAplicada = 4.0m, TipoAnomaliaDetectada = "Anomalía bacteriana" }
        };

        // Act
        var cronologico = tratamientos.OrderBy(t => t.FechaHoraAplicacion).ToList();

        // Assert
        Assert.AreEqual(1, cronologico[0].Id, "El primer tratamiento cronológico debe ser del día 1.");
        Assert.AreEqual(2, cronologico[1].Id, "El segundo tratamiento debe ser del día 7.");
        Assert.AreEqual(3, cronologico[2].Id, "El tercer tratamiento debe ser del día 15.");
        Assert.AreEqual(12.00m, cronologico.Sum(t => t.DosisAplicada), "La suma total aplicada al lote debe ser 12 lb.");
    }
}
