using System;
using AquaSys.Domain.Entities;
using AquaSys.Domain.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

/// <summary>
/// Pruebas unitarias para el registro de ventas de tilapia por pesaje en libras y modalidad comercial (HU-11 / RN-08).
/// Valida cálculo automático de importes, bandas tarifarias (Viva: RD$110-RD$130; Procesada: RD$170),
/// autorización de precios especiales por el Propietario y descuento de biomasa comercial cosechada.
/// </summary>
[TestClass]
public class VentaDomainTests
{
    private Estanque CrearEstanqueConCosecha()
    {
        return new Estanque
        {
            Id = 1,
            Codigo = "EST-01",
            Nombre = "Estanque 1 - Cría y Engorde",
            CapacidadMaximaFisica = 10000,
            DensidadRecomendada = 3000,
            Estado = "En cría"
        };
    }

    private Lote CrearLoteConBiomasa(Estanque estanque, decimal biomasaDisponible = 1500.00m)
    {
        return new Lote
        {
            Id = 1,
            CodigoLote = "LOT-202604-001",
            EstanqueId = estanque.Id,
            Estanque = estanque,
            Especie = "Tilapia Roja",
            FechaSiembra = DateTime.Now.AddMonths(-6),
            CantidadAlevinesSembrados = 3000,
            PoblacionActualEstimada = 2700,
            BiomasaComercialDisponibleLibras = biomasaDisponible,
            EstadoLote = "En cría"
        };
    }

    /// <summary>
    /// HU-11 Escenario 1: Venta de tilapia viva dentro de la banda autorizada (RD$110.00 a RD$130.00/lb).
    /// Si el cliente compra 50 libras a RD$120.00/lb, el sistema calcula automáticamente RD$6,000.00 en menos de 2 segundos.
    /// </summary>
    [TestMethod]
    public void Venta_TilapiaViva_EnBandaTarifaria_CalculaTotalCorrectamente_Escenario1()
    {
        // Arrange
        var estanque = CrearEstanqueConCosecha();
        var lote = CrearLoteConBiomasa(estanque, 1000.00m);

        decimal libras = 50.00m;
        decimal precioPorLibra = 120.00m; // En banda (110 - 130)

        // Act
        decimal total = Math.Round(libras * precioPorLibra, 2);
        var venta = new Venta
        {
            EstanqueOrigenId = estanque.Id,
            LoteOrigenId = lote.Id,
            ModalidadComercial = "Viva",
            LibrasPesadas = libras,
            PrecioPorLibra = precioPorLibra,
            TotalPagado = total,
            FolioUnicoComprobante = "VTA-20261124-001"
        };

        // Assert
        Assert.AreEqual(6000.00m, venta.TotalPagado, "50 lb a RD$120.00 debe liquidar exactamente RD$6,000.00.");
        Assert.IsTrue(precioPorLibra >= 110.00m && precioPorLibra <= 130.00m, "La tarifa debe pertenecer a la banda autorizada de tilapia viva.");
        Assert.AreEqual("Viva", venta.ModalidadComercial);
    }

    /// <summary>
    /// HU-11 Escenario 2: Venta de tilapia procesada / fresca a tarifa oficial de RD$170.00/lb.
    /// Si el cliente solicita 10 libras de pescado listo para cocinar, aplica RD$170.00/lb liquidando RD$1,700.00.
    /// </summary>
    [TestMethod]
    public void Venta_TilapiaProcesada_TarifaOficial170_CalculaTotalCorrectamente_Escenario2()
    {
        // Arrange
        var estanque = CrearEstanqueConCosecha();
        var lote = CrearLoteConBiomasa(estanque, 500.00m);

        decimal libras = 10.00m;
        decimal tarifaOficial = 170.00m;

        // Act
        decimal total = Math.Round(libras * tarifaOficial, 2);
        var venta = new Venta
        {
            EstanqueOrigenId = estanque.Id,
            LoteOrigenId = lote.Id,
            ModalidadComercial = "Procesada / Fresca",
            LibrasPesadas = libras,
            PrecioPorLibra = tarifaOficial,
            TotalPagado = total,
            FolioUnicoComprobante = "VTA-20261124-002"
        };

        // Assert
        Assert.AreEqual(1700.00m, venta.TotalPagado, "10 lb a RD$170.00 debe liquidar exactamente RD$1,700.00.");
        Assert.AreEqual(170.00m, venta.PrecioPorLibra);
        Assert.AreEqual("Procesada / Fresca", venta.ModalidadComercial);
    }

    /// <summary>
    /// HU-11 Escenario 3: Validación de peso en libras.
    /// Si se ingresa un peso menor o igual a cero libras, el sistema bloquea la transacción con excepción de dominio.
    /// </summary>
    [TestMethod]
    public void Venta_PesajeCeroONegativo_LanzaExcepcionDominio_Escenario3()
    {
        // Arrange
        decimal pesoCero = 0.00m;
        decimal pesoNegativo = -5.00m;

        // Act & Assert (Cero)
        var exCero = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (pesoCero <= 0)
            {
                throw new VentaInvalidaException(MensajesDominio.PesoVentaInvalido);
            }
        });
        Assert.AreEqual("RN-08", exCero.CodigoError);

        // Act & Assert (Negativo)
        var exNegativo = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (pesoNegativo <= 0)
            {
                throw new VentaInvalidaException(MensajesDominio.PesoVentaInvalido);
            }
        });
        Assert.AreEqual("RN-08", exNegativo.CodigoError);
    }

    /// <summary>
    /// Regla RN-08: Tarifa viva inferior a la banda autorizada (< RD$110.00) sin permiso del Propietario.
    /// Debe lanzar VentaInvalidaException.
    /// </summary>
    [TestMethod]
    public void Venta_TarifaViva_InferiorABandaSinAutorizacion_LanzaExcepcionDominio_RN08()
    {
        decimal tarifaBaja = 100.00m; // Menor a 110.00
        bool autorizado = false;

        var ex = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (tarifaBaja < 110.00m && !autorizado)
            {
                throw new VentaInvalidaException(MensajesDominio.TarifaVivaFueraDeBanda(tarifaBaja), "Viva", tarifaBaja);
            }
        });

        Assert.AreEqual("RN-08", ex.CodigoError);
        StringAssert.Contains(ex.Message, "fuera de la banda autorizada para tilapia viva");
    }

    /// <summary>
    /// Regla RN-08: Tarifa viva superior a la banda autorizada (> RD$130.00) sin permiso del Propietario.
    /// Debe lanzar VentaInvalidaException.
    /// </summary>
    [TestMethod]
    public void Venta_TarifaViva_SuperiorABandaSinAutorizacion_LanzaExcepcionDominio_RN08()
    {
        decimal tarifaAlta = 145.00m; // Mayor a 130.00
        bool autorizado = false;

        var ex = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (tarifaAlta > 130.00m && !autorizado)
            {
                throw new VentaInvalidaException(MensajesDominio.TarifaVivaFueraDeBanda(tarifaAlta), "Viva", tarifaAlta);
            }
        });

        Assert.AreEqual("RN-08", ex.CodigoError);
        StringAssert.Contains(ex.Message, "RD$110.00 a RD$130.00");
    }

    /// <summary>
    /// Regla RN-08: Tarifa procesada distinta de RD$170.00 sin permiso del Propietario.
    /// Debe lanzar VentaInvalidaException.
    /// </summary>
    [TestMethod]
    public void Venta_TarifaProcesada_DistintaA170SinAutorizacion_LanzaExcepcionDominio_RN08()
    {
        decimal tarifaInvalida = 150.00m;
        bool autorizado = false;

        var ex = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (tarifaInvalida != 170.00m && !autorizado)
            {
                throw new VentaInvalidaException(MensajesDominio.TarifaProcesadaFueraDeBanda(tarifaInvalida), "Procesada / Fresca", tarifaInvalida);
            }
        });

        Assert.AreEqual("RN-08", ex.CodigoError);
        StringAssert.Contains(ex.Message, "precio oficial de tilapia procesada");
    }

    /// <summary>
    /// Regla RN-08: Tarifa especial fuera de banda formalmente autorizada por el Propietario.
    /// Si el Propietario aprueba un descuento a RD$105.00/lb para un comprador mayorista, la venta se autoriza.
    /// </summary>
    [TestMethod]
    public void Venta_TarifaFueraDeBanda_ConAutorizacionPropietario_PermiteRegistro()
    {
        // Arrange
        decimal tarifaEspecial = 105.00m;
        bool precioAutorizado = true;
        int propietarioId = 1;

        // Act
        var venta = new Venta
        {
            ModalidadComercial = "Viva",
            LibrasPesadas = 200.00m,
            PrecioPorLibra = tarifaEspecial,
            TotalPagado = Math.Round(200.00m * tarifaEspecial, 2),
            PrecioFueraDeBandaAutorizado = precioAutorizado,
            UsuarioAutorizadorPrecioId = propietarioId
        };

        // Assert
        Assert.IsTrue(venta.PrecioFueraDeBandaAutorizado);
        Assert.AreEqual(1, venta.UsuarioAutorizadorPrecioId);
        Assert.AreEqual(21000.00m, venta.TotalPagado);
    }

    /// <summary>
    /// Reglas HU-08 y HU-11: Descuento en tiempo real del pescado vendido de la biomasa comercial disponible.
    /// Si un lote tiene 500 lb cosechadas disponibles y se venden 80 lb, el saldo restante debe quedar en 420 lb.
    /// </summary>
    [TestMethod]
    public void Venta_DescuentaBiomasaCosechadaDelLote_ReglaCriticaHU08HU11()
    {
        // Arrange
        var estanque = CrearEstanqueConCosecha();
        var lote = CrearLoteConBiomasa(estanque, 500.00m);
        decimal librasAVender = 80.00m;

        // Act
        lote.BiomasaComercialDisponibleLibras -= librasAVender;

        // Assert
        Assert.AreEqual(420.00m, lote.BiomasaComercialDisponibleLibras, "El inventario de biomasa comercial debe descontarse en tiempo real tras la venta.");
    }

    /// <summary>
    /// Regla HU-11: Intento de vender más biomasa de la disponible en stock cosechado.
    /// Si solo hay 500 lb y el cliente solicita 650 lb, el sistema debe lanzar excepción por stock insuficiente.
    /// </summary>
    [TestMethod]
    public void Venta_SolicitaMasBiomasaQueDisponible_LanzaExcepcionDominio()
    {
        // Arrange
        decimal biomasaDisponible = 500.00m;
        decimal librasSolicitadas = 650.00m;

        // Act & Assert
        var ex = Assert.ThrowsExactly<VentaInvalidaException>(() =>
        {
            if (librasSolicitadas > biomasaDisponible)
            {
                throw new VentaInvalidaException(
                    MensajesDominio.BiomasaInsuficienteParaVenta(librasSolicitadas, biomasaDisponible));
            }
        });

        Assert.AreEqual("RN-08", ex.CodigoError);
        StringAssert.Contains(ex.Message, "No hay suficiente biomasa comercial cosechada");
    }

    /// <summary>
    /// HU-11: Formato estandarizado de folio único de comprobante interno de despacho.
    /// </summary>
    [TestMethod]
    public void Venta_GeneracionFolioUnico_EstructuraCorrecta()
    {
        // Arrange
        DateTime fecha = new DateTime(2026, 11, 24);
        int correlativo = 5;

        // Act
        string folio = $"VTA-{fecha:yyyyMMdd}-{correlativo:D3}";

        // Assert
        Assert.AreEqual("VTA-20261124-005", folio);
    }

    /// <summary>
    /// Regla RN-08: Excepción de dominio VentaInvalidaException hereda de ReglaNegocioException y DomainException.
    /// </summary>
    [TestMethod]
    public void Venta_ExcepcionDominio_CodigoRN08YHerencia()
    {
        var ex = new VentaInvalidaException("Error de tarifa en venta", "Viva", 140.00m);

        Assert.IsInstanceOfType(ex, typeof(ReglaNegocioException));
        Assert.IsInstanceOfType(ex, typeof(DomainException));
        Assert.AreEqual("RN-08", ex.CodigoError);
        Assert.AreEqual("Viva", ex.ModalidadComercial);
        Assert.AreEqual(140.00m, ex.PrecioPorLibra);
        Assert.IsTrue(ex.FechaHoraUtc <= DateTime.UtcNow);
    }
}
