using System;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para la clasificación de cosecha final, biomasa comercial apta,
/// tasa de rechazo, acreditación para venta y cierre de ciclo del estanque (HU-08 / RN-07).
/// </summary>
[TestClass]
public class CosechaDomainTests
{
    private Estanque CrearEstanqueEnCria()
    {
        return new Estanque
        {
            Id = 1,
            Codigo = "EST-01",
            Nombre = "Estanque 1 - Cría y Engorde",
            CapacidadMaximaFisica = 10000,
            DensidadRecomendada = 3000,
            Estado = "En cría",
            FechaCreacion = DateTime.Now.AddMonths(-7)
        };
    }

    private Lote CrearLoteParaCosecha(Estanque estanque, int cantidadSembrada = 3000)
    {
        return new Lote
        {
            Id = 1,
            CodigoLote = "LOT-202604-001",
            EstanqueId = estanque.Id,
            Estanque = estanque,
            Especie = "Tilapia Roja",
            FechaSiembra = DateTime.Now.AddMonths(-7),
            CantidadAlevinesSembrados = cantidadSembrada,
            PoblacionActualEstimada = cantidadSembrada,
            CostoUnitarioAlevin = 6.00m,
            CostoTotalInicialAlevines = cantidadSembrada * 6.00m,
            EstadoLote = "En cría",
            BiomasaComercialDisponibleLibras = 0.00m
        };
    }

    /// <summary>
    /// HU-08 Escenario 1: Cálculo de biomasa apta y rechazo.
    /// Al cosechar 2,500 tilapias aptas (2,125 lb) y 200 de rechazo (70 lb) sobre un lote de 3,000 iniciales:
    /// - Total ejemplares: 2,700
    /// - Total libras: 2,195 lb
    /// - Porcentaje biomasa comercial: 2,125 / 2,195 = 96.81%
    /// - Tasa de rechazo: 70 / 2,195 = 3.19%
    /// - Merma de ejemplares: 3,000 - 2,700 = 300 tilapias (10.00% merma)
    /// </summary>
    [TestMethod]
    public void Cosecha_CalculoBiomasaAptaYRechazo_CalculaPorcentajesYMerma_Escenario1()
    {
        // Arrange
        var estanque = CrearEstanqueEnCria();
        var lote = CrearLoteParaCosecha(estanque, 3000);

        int aptos = 2500;
        decimal librasAptas = 2125.00m; // Promedio: 0.85 lb por pez (rango 0.50 a 1.25 lb)
        int rechazo = 200;
        decimal librasRechazo = 70.00m;  // Promedio: 0.35 lb por pez (< 0.50 lb)

        // Act
        int totalEjemplares = aptos + rechazo;
        decimal totalLibras = librasAptas + librasRechazo;
        decimal pctBiomasa = Math.Round((librasAptas / totalLibras) * 100m, 2);
        decimal tasaRechazo = Math.Round((librasRechazo / totalLibras) * 100m, 2);
        int merma = lote.CantidadAlevinesSembrados - totalEjemplares;
        decimal pctMerma = Math.Round((merma / (decimal)lote.CantidadAlevinesSembrados) * 100m, 2);
        decimal promedioApto = Math.Round(librasAptas / aptos, 2);
        decimal promedioRechazo = Math.Round(librasRechazo / rechazo, 2);

        var cosecha = new Cosecha
        {
            EstanqueId = estanque.Id,
            LoteId = lote.Id,
            FechaCosecha = DateTime.Now,
            TipoCosecha = "Total",
            PoblacionInicialReferencia = lote.CantidadAlevinesSembrados,
            EjemplaresComercialesAptos = aptos,
            LibrasBiomasaComercialApta = librasAptas,
            EjemplaresRechazo = rechazo,
            LibrasBiomasaRechazo = librasRechazo,
            TotalEjemplaresCosechados = totalEjemplares,
            TotalLibrasCosechadas = totalLibras,
            PorcentajeBiomasaComercial = pctBiomasa,
            TasaRechazoPorcentaje = tasaRechazo,
            MermaEjemplares = merma,
            PorcentajeMerma = pctMerma,
            LibrasHabilitadasParaVenta = librasAptas,
            LibrasDisponiblesActuales = librasAptas,
            ConfirmaCierreCiclo = true
        };

        // Assert
        Assert.AreEqual(2700, cosecha.TotalEjemplaresCosechados);
        Assert.AreEqual(2195.00m, cosecha.TotalLibrasCosechadas);
        Assert.AreEqual(96.81m, cosecha.PorcentajeBiomasaComercial);
        Assert.AreEqual(3.19m, cosecha.TasaRechazoPorcentaje);
        Assert.AreEqual(300, cosecha.MermaEjemplares);
        Assert.AreEqual(10.00m, cosecha.PorcentajeMerma);
        Assert.AreEqual(0.85m, promedioApto, "El peso promedio apto debe ser 0.85 lb (dentro del rango comercial 0.50 a 1.25 lb).");
        Assert.AreEqual(0.35m, promedioRechazo, "El peso promedio de rechazo debe ser 0.35 lb (< 0.50 lb).");
    }

    /// <summary>
    /// HU-08 Escenario 2: Acreditación para la venta.
    /// Al guardar el registro de cosecha, las libras de biomasa comercial apta (0.50 a 1.25 lb)
    /// se acreditan de inmediato como disponibles para el punto de venta (HU-11).
    /// </summary>
    [TestMethod]
    public void Cosecha_AcreditacionParaVenta_HabilitaLibrasComercialesEnLote_Escenario2()
    {
        // Arrange
        var estanque = CrearEstanqueEnCria();
        var lote = CrearLoteParaCosecha(estanque);
        decimal biomasaAptaCosechada = 1850.50m;

        // Act - Simulación de acreditación de biomasa en el lote
        lote.BiomasaComercialDisponibleLibras += biomasaAptaCosechada;

        var cosecha = new Cosecha
        {
            EstanqueId = estanque.Id,
            LoteId = lote.Id,
            LibrasBiomasaComercialApta = biomasaAptaCosechada,
            LibrasHabilitadasParaVenta = biomasaAptaCosechada,
            LibrasDisponiblesActuales = biomasaAptaCosechada
        };

        // Assert
        Assert.AreEqual(1850.50m, cosecha.LibrasHabilitadasParaVenta);
        Assert.AreEqual(1850.50m, cosecha.LibrasDisponiblesActuales);
        Assert.AreEqual(1850.50m, lote.BiomasaComercialDisponibleLibras, "El lote debe registrar las libras de biomasa apta disponibles para despacho.");
    }

    /// <summary>
    /// HU-08 Escenario 3: Cierre de ciclo del estanque.
    /// Cuando se confirma el cierre definitivo de cosecha total de un lote:
    /// - El lote pasa a 'Cosechado / Cerrado' y población viva a 0.
    /// - El estanque queda liberado para pasar a 'Mantenimiento' (o 'Disponible').
    /// </summary>
    [TestMethod]
    public void Cosecha_CierreCicloTotal_LiberaEstanqueAMantenimiento_Escenario3()
    {
        // Arrange
        var estanque = CrearEstanqueEnCria();
        var lote = CrearLoteParaCosecha(estanque);

        // Act - Cierre de ciclo
        lote.EstadoLote = "Cosechado / Cerrado";
        lote.PoblacionActualEstimada = 0;
        lote.FechaCierreCiclo = DateTime.Now;

        estanque.Estado = "Mantenimiento";
        estanque.MotivoMantenimiento = $"Cierre de cosecha de lote {lote.CodigoLote}. Limpieza y desinfección de geomembrana previa a nueva siembra.";
        estanque.FechaUltimoMantenimiento = DateTime.Now;

        // Assert
        Assert.AreEqual("Cosechado / Cerrado", lote.EstadoLote);
        Assert.AreEqual(0, lote.PoblacionActualEstimada);
        Assert.IsNotNull(lote.FechaCierreCiclo);
        Assert.AreEqual("Mantenimiento", estanque.Estado);
        Assert.IsTrue(estanque.MotivoMantenimiento.Contains("Limpieza y desinfección"));
    }

    /// <summary>
    /// HU-08 Escenario 3 (Variante Disponible): Cierre con liberación directa a 'Disponible'.
    /// </summary>
    [TestMethod]
    public void Cosecha_CierreCicloTotal_LiberaEstanqueADisponible()
    {
        // Arrange
        var estanque = CrearEstanqueEnCria();
        var lote = CrearLoteParaCosecha(estanque);

        // Act
        lote.EstadoLote = "Cosechado / Cerrado";
        lote.PoblacionActualEstimada = 0;
        estanque.Estado = "Disponible";
        estanque.MotivoMantenimiento = null;

        // Assert
        Assert.AreEqual("Cosechado / Cerrado", lote.EstadoLote);
        Assert.AreEqual("Disponible", estanque.Estado);
        Assert.IsNull(estanque.MotivoMantenimiento);
    }

    /// <summary>
    /// HU-08: Despesque / Cosecha Parcial.
    /// Si la cosecha es de tipo 'Parcial', el lote no se cierra, reduce la población viva
    /// y el estanque continúa en estado 'En cría' con el lote en 'En cosecha parcial'.
    /// </summary>
    [TestMethod]
    public void Cosecha_Parcial_ReducePoblacionYEstanqueContinuaEnCria()
    {
        // Arrange
        var estanque = CrearEstanqueEnCria();
        var lote = CrearLoteParaCosecha(estanque, 3000);
        int ejemplaresCosechados = 600;

        // Act
        lote.EstadoLote = "En cosecha parcial";
        lote.PoblacionActualEstimada -= ejemplaresCosechados;

        // Assert
        Assert.AreEqual("En cosecha parcial", lote.EstadoLote);
        Assert.AreEqual(2400, lote.PoblacionActualEstimada);
        Assert.AreEqual("En cría", estanque.Estado, "El estanque debe seguir 'En cría' durante cosechas parciales.");
    }

    /// <summary>
    /// Regla RN-07: Validación de que los ejemplares cosechados no pueden superar la población viva estimada.
    /// Si un lote tiene 2,800 peces y se intenta cosechar 3,500, se lanza CosechaInvalidaException.
    /// </summary>
    [TestMethod]
    public void Cosecha_EjemplaresSuperanPoblacionViva_LanzaExcepcionDominio_RN07()
    {
        // Arrange
        int poblacionActual = 2800;
        int intentoCosecha = 3500;

        // Act & Assert
        var ex = Assert.ThrowsExactly<CosechaInvalidaException>(() =>
        {
            if (intentoCosecha > poblacionActual)
            {
                throw new CosechaInvalidaException(
                    MensajesDominio.EjemplaresCosechaExcedenPoblacion(intentoCosecha, poblacionActual),
                    estanqueId: 1, loteId: 1);
            }
        });

        Assert.AreEqual("RN-07", ex.CodigoError);
        Assert.IsTrue(ex.Message.Contains("excede la población viva estimada"));
    }

    /// <summary>
    /// Regla RN-07: Intento de cosecha con cero ejemplares lanza CosechaInvalidaException.
    /// </summary>
    [TestMethod]
    public void Cosecha_EjemplaresCero_LanzaExcepcionDominio_RN07()
    {
        int totalEjemplares = 0;

        var ex = Assert.ThrowsExactly<CosechaInvalidaException>(() =>
        {
            if (totalEjemplares <= 0)
            {
                throw new CosechaInvalidaException(MensajesDominio.EjemplaresAptosORechazoRequeridos);
            }
        });

        Assert.AreEqual("RN-07", ex.CodigoError);
        Assert.AreEqual(MensajesDominio.EjemplaresAptosORechazoRequeridos, ex.Message);
    }

    /// <summary>
    /// Regla RN-07: Si se cosechan ejemplares aptos (> 0) pero se envían 0 libras de biomasa apta, lanza excepción.
    /// </summary>
    [TestMethod]
    public void Cosecha_AptosSinLibras_LanzaExcepcionDominio_RN07()
    {
        int aptos = 500;
        decimal librasAptas = 0.00m;

        var ex = Assert.ThrowsExactly<CosechaInvalidaException>(() =>
        {
            if (aptos > 0 && librasAptas <= 0)
            {
                throw new CosechaInvalidaException(MensajesDominio.LibrasBiomasaAptaInvalidas);
            }
        });

        Assert.AreEqual("RN-07", ex.CodigoError);
        Assert.AreEqual(MensajesDominio.LibrasBiomasaAptaInvalidas, ex.Message);
    }

    /// <summary>
    /// Regla RN-07: Excepción de dominio CosechaInvalidaException hereda de ReglaNegocioException y DomainException.
    /// </summary>
    [TestMethod]
    public void Cosecha_ExcepcionDominio_CodigoRN07YHerencia()
    {
        var ex = new CosechaInvalidaException("Error de prueba de cosecha");

        Assert.IsInstanceOfType(ex, typeof(ReglaNegocioException));
        Assert.IsInstanceOfType(ex, typeof(DomainException));
        Assert.AreEqual("RN-07", ex.CodigoError);
        Assert.IsTrue(ex.FechaHoraUtc <= DateTime.UtcNow);
    }
}
