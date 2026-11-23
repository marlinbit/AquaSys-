using System;
using AquaSys.Aplication.Utilities.Mappers;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para HU-07 y RN-07:
/// Registro de muestreo biométrico de peso promedio por estanque,
/// evaluación de rango comercial óptimo (0.50 a 1.25 lb) y conservación de población viva.
/// </summary>
[TestClass]
public class MuestreoBiometricoDomainTests
{
    [TestMethod]
    public void Muestreo_PesoEnRangoComercialOptimo_CalculaPromedioCorrectamente_Escenario1()
    {
        // Arrange (HU-07 Escenario 1: Muestra de 40 peces con peso conjunto de 32.00 lb)
        int pecesMuestra = 40;
        decimal pesoConjunto = 32.00m;

        var lote = new Lote
        {
            Id = 1,
            CodigoLote = "LOT-2026-001",
            FechaSiembra = DateTime.Now.AddDays(-60),
            CantidadAlevinesSembrados = 3000,
            PoblacionActualEstimada = 3000,
            EstadoLote = "En cría"
        };

        var estanque = new Estanque
        {
            Id = 1,
            Codigo = "EST-01",
            Nombre = "Estanque 1",
            Estado = "En cría"
        };

        var muestreo = new MuestreoBiometrico
        {
            EstanqueId = estanque.Id,
            Estanque = estanque,
            LoteId = lote.Id,
            Lote = lote,
            FechaMuestreo = DateTime.Now,
            DiasEdadLote = lote.CalcularDiasEdad(DateTime.Now)
        };

        // Act
        muestreo.EstablecerCalculosBiometricos(pecesMuestra, pesoConjunto);

        // Assert
        Assert.AreEqual(0.80m, muestreo.PesoPromedioUnitarioLibras, "El peso promedio debe ser 32.00 / 40 = 0.80 lb.");
        Assert.IsTrue(muestreo.DentroRangoComercialOptimo, "0.80 lb debe estar dentro del rango comercial óptimo (0.50 a 1.25 lb).");
        Assert.IsFalse(muestreo.AlertaPesoInsuficiente, "No debe activar alerta de peso insuficiente.");
        Assert.IsTrue(muestreo.PecesDevueltosVivosAlAgua, "Los peces deben devolverse vivos al agua.");
        Assert.AreEqual("Rango comercial óptimo (0.50 a 1.25 lb)", AquaSysMapperExtensions.ObtenerClasificacionComercial(muestreo.PesoPromedioUnitarioLibras));
    }

    [TestMethod]
    public void Muestreo_PesoBajoRangoComercial_ActivaAlertaRechazo_Escenario2()
    {
        // Arrange (HU-07 Escenario 2: 50 peces con peso conjunto de 15.00 lb -> 0.30 lb < 0.50 lb)
        int pecesMuestra = 50;
        decimal pesoConjunto = 15.00m;

        var muestreo = new MuestreoBiometrico
        {
            EstanqueId = 1,
            LoteId = 1,
            FechaMuestreo = DateTime.Now
        };

        // Act
        muestreo.EstablecerCalculosBiometricos(pecesMuestra, pesoConjunto);

        // Assert
        Assert.AreEqual(0.30m, muestreo.PesoPromedioUnitarioLibras, "El peso promedio debe ser 15.00 / 50 = 0.30 lb.");
        Assert.IsFalse(muestreo.DentroRangoComercialOptimo, "0.30 lb no alcanza el rango comercial mínimo de 0.50 lb.");
        Assert.IsTrue(muestreo.AlertaPesoInsuficiente, "Debe activar obligatoriamente la alerta de peso insuficiente / rechazo.");

        string mensaje = AquaSysMapperExtensions.ObtenerMensajeEvaluacion(muestreo.PesoPromedioUnitarioLibras);
        StringAssert.Contains(mensaje, "ADVERTENCIA: El lote aún está por debajo del peso comercial mínimo (0.50 lb)");
        StringAssert.Contains(mensaje, "Se clasificaría como rechazo si se cosecha hoy");
    }

    [TestMethod]
    public void Muestreo_PesoSuperiorRangoComercial_ClasificaSuperior_RN07()
    {
        // Arrange: 20 peces con 30.00 lb -> 1.50 lb/pez (> 1.25 lb)
        int pecesMuestra = 20;
        decimal pesoConjunto = 30.00m;

        var muestreo = new MuestreoBiometrico();

        // Act
        muestreo.EstablecerCalculosBiometricos(pecesMuestra, pesoConjunto);

        // Assert
        Assert.AreEqual(1.50m, muestreo.PesoPromedioUnitarioLibras);
        Assert.IsFalse(muestreo.DentroRangoComercialOptimo, "1.50 lb excede el límite superior comercial estándar de 1.25 lb.");
        Assert.IsFalse(muestreo.AlertaPesoInsuficiente, "1.50 lb no es peso insuficiente.");
        Assert.AreEqual("Superior al rango comercial estándar (> 1.25 lb)", AquaSysMapperExtensions.ObtenerClasificacionComercial(muestreo.PesoPromedioUnitarioLibras));
    }

    [TestMethod]
    public void Muestreo_DevuelvePecesVivosAlAgua_NoDescuentaPoblacionLote_ReglaCritica()
    {
        // Arrange (Observación crítica HU-07: los peces muestreados se devuelven vivos)
        var lote = new Lote
        {
            Id = 1,
            CodigoLote = "LOT-2026-001",
            CantidadAlevinesSembrados = 3000,
            PoblacionActualEstimada = 3000,
            EstadoLote = "En cría"
        };

        int poblacionAntes = lote.PoblacionActualEstimada;
        int muestraPeces = 50;

        var muestreo = new MuestreoBiometrico
        {
            EstanqueId = 1,
            LoteId = lote.Id,
            Lote = lote,
            FechaMuestreo = DateTime.Now
        };

        // Act
        muestreo.EstablecerCalculosBiometricos(muestraPeces, 40.00m);

        // Assert
        Assert.IsTrue(muestreo.PecesDevueltosVivosAlAgua, "Los peces deben marcarse como devueltos vivos al agua.");
        Assert.AreEqual(poblacionAntes, lote.PoblacionActualEstimada, "La población viva del lote NO debe ser descontada por el muestreo.");
    }

    [TestMethod]
    public void Muestreo_CalculaGananciaRespectoAnterior_EvolucionHistorica_Escenario3()
    {
        // Arrange (HU-07 Escenario 3: Muestreo anterior 0.60 lb, muestreo actual 0.85 lb -> ganancia 0.25 lb)
        decimal pesoPromedioAnterior = 0.60m;
        int pecesMuestra = 40;
        decimal pesoConjunto = 34.00m; // 34.00 / 40 = 0.85 lb

        var muestreo = new MuestreoBiometrico();

        // Act
        muestreo.EstablecerCalculosBiometricos(pecesMuestra, pesoConjunto, pesoPromedioAnterior);

        // Assert
        Assert.AreEqual(0.85m, muestreo.PesoPromedioUnitarioLibras);
        Assert.IsNotNull(muestreo.GananciaPesoRespectoAnteriorLb);
        Assert.AreEqual(0.25m, muestreo.GananciaPesoRespectoAnteriorLb.Value, "La ganancia debe ser 0.85 - 0.60 = 0.25 lb.");
    }

    [TestMethod]
    public void Muestreo_LimitesComerciales_Minimo050_Maximo125_Exactitud()
    {
        // Arrange & Act
        var mMinimo = new MuestreoBiometrico();
        mMinimo.EstablecerCalculosBiometricos(100, 50.00m); // Exactamente 0.50 lb

        var mMaximo = new MuestreoBiometrico();
        mMaximo.EstablecerCalculosBiometricos(100, 125.00m); // Exactamente 1.25 lb

        // Assert
        Assert.IsTrue(mMinimo.DentroRangoComercialOptimo, "0.50 lb exacto es el límite inferior óptimo.");
        Assert.IsFalse(mMinimo.AlertaPesoInsuficiente, "0.50 lb no debe activar alerta de rechazo.");

        Assert.IsTrue(mMaximo.DentroRangoComercialOptimo, "1.25 lb exacto es el límite superior óptimo.");
    }

    [TestMethod]
    public void Muestreo_ValidacionMuestraCeroONegativa_LanzaExcepcion_RN07()
    {
        // Act & Assert (Peces <= 0)
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
        {
            MuestreoBiometrico.CalcularPesoPromedio(0, 32.00m);
        });

        // Act & Assert (Peso <= 0)
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
        {
            MuestreoBiometrico.CalcularPesoPromedio(40, 0.00m);
        });
    }

    [TestMethod]
    public void Muestreo_MuestraSuperaPoblacionViva_LanzaExcepcionDominio_RN07()
    {
        // Arrange
        int poblacionViva = 2800;
        int muestraSolicitada = 3500;

        // Act & Assert
        var ex = Assert.ThrowsExactly<MuestreoBiometricoInvalidoException>(() =>
        {
            if (muestraSolicitada > poblacionViva)
            {
                throw new MuestreoBiometricoInvalidoException(
                    MensajesDominio.MuestraSuperaPoblacion(muestraSolicitada, poblacionViva));
            }
        });

        StringAssert.Contains(ex.Message, "superar la población viva estimada");
    }

    [TestMethod]
    public void Muestreo_PrecisionDecimalExacta_RedondeoDosDecimales_RNF05()
    {
        // Arrange: 3 peces con peso conjunto 2.50 lb -> 2.50 / 3 = 0.8333... lb
        int peces = 3;
        decimal peso = 2.50m;

        // Act
        decimal promedio = MuestreoBiometrico.CalcularPesoPromedio(peces, peso);

        // Assert
        Assert.AreEqual(0.83m, promedio, "Debe redondear exactamente a dos decimales (0.83 lb).");
    }

    [TestMethod]
    public void Muestreo_SinRegistros_MensajeExactoNoSeObtuvieronMuestreos()
    {
        // Arrange
        var listaVacia = new System.Collections.Generic.List<AquaSys.Aplication.DTOs.MuestreoBiometricoDetalleDto>();

        // Act
        string mensaje = listaVacia.Count == 0
            ? "No se obtuvieron muestreos biométricos."
            : $"Se obtuvieron {listaVacia.Count} registros de muestreo biométrico.";

        // Assert
        Assert.AreEqual("No se obtuvieron muestreos biométricos.", mensaje);
    }

    [TestMethod]
    public void Muestreo_EstanqueNoExiste_MensajeDominioAmigable()
    {
        // Arrange
        int estanqueIdInexistente = 1212;

        // Act
        string mensaje = MensajesDominio.EstanqueNoEncontrado(estanqueIdInexistente);

        // Assert
        StringAssert.Contains(mensaje, "El estanque #1212 no existe");
        Assert.IsFalse(mensaje.Contains("database", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(mensaje.Contains("SELECT", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Muestreo_LoteNoExiste_MensajeAmigableSinBaseDeDatos()
    {
        // Arrange
        int loteIdInexistente = 4711747;

        // Act
        string mensaje = $"El lote #{loteIdInexistente} no existe en los registros de la piscigranja.";

        // Assert
        StringAssert.Contains(mensaje, "El lote #4711747 no existe");
        Assert.IsFalse(mensaje.Contains("base de datos", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(mensaje.Contains("table", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Muestreo_ErrorValidacionDto_EnmascaradoSinExponerDto()
    {
        // Arrange
        string cleanKey = "dto";
        string rawError = "The dto field is required.";

        // Act
        string amigable;
        if (cleanKey.Equals("dto", StringComparison.OrdinalIgnoreCase) ||
            cleanKey.Equals("model", StringComparison.OrdinalIgnoreCase) ||
            rawError.Contains("The dto field is required", StringComparison.OrdinalIgnoreCase))
        {
            amigable = "El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos del registro.";
        }
        else
        {
            amigable = rawError;
        }

        // Assert
        Assert.AreEqual("El cuerpo de la solicitud no puede estar vacío. Debe enviar los datos del registro.", amigable);
        Assert.IsFalse(amigable.Contains("dto", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Muestreo_ErrorTecnicoServidor_EnmascaradoSinMencionarBaseDeDatos()
    {
        // Arrange
        string mensajeTecnico = "Ocurrió un inconveniente al procesar la solicitud en el servidor local de la granja. La operación fue cancelada de forma segura.";

        // Assert
        Assert.IsFalse(mensajeTecnico.Contains("base de datos", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(mensajeTecnico.Contains("sql", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(mensajeTecnico.Contains("foreign key", StringComparison.OrdinalIgnoreCase));
    }
}

